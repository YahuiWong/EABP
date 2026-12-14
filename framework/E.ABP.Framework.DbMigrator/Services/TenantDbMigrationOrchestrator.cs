using System.Reflection;
using System.Data.Common;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using E.ABP.Framework.DbMigrator.Etos;
using E.ABP.Framework.DbMigrator.Models;
using E.ABP.Framework.DbMigrator.Options;
using E.ABP.Framework.EventBus;
using E.ABP.Framework.SqlSugarCore;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlSugar;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Framework.DbMigrator.Services;

public class TenantDbMigrationOrchestrator : ITenantDbMigrationOrchestrator, ITransientDependency
{
    private static readonly Regex VersionPattern = new("^V(?<version>[0-9_]+)__", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly DbMigratorOptions _options;
    private readonly ITenantRuntimeConfigProvider _tenantRuntimeConfigProvider;
    private readonly IEabpEventPublisher _eventPublisher;
    private readonly IServiceProvider _serviceProvider;
    private readonly ICurrentTenant _currentTenant;
    private readonly IDbSeedContributorExecutor _seedExecutor;
    private readonly ILogger<TenantDbMigrationOrchestrator> _logger;

    public TenantDbMigrationOrchestrator(
        ITenantRuntimeConfigProvider tenantRuntimeConfigProvider,
        IEabpEventPublisher eventPublisher,
        IServiceProvider serviceProvider,
        ICurrentTenant currentTenant,
        IDbSeedContributorExecutor seedExecutor,
        IOptions<DbMigratorOptions> options,
        ILogger<TenantDbMigrationOrchestrator> logger)
    {
        _tenantRuntimeConfigProvider = tenantRuntimeConfigProvider;
        _eventPublisher = eventPublisher;
        _serviceProvider = serviceProvider;
        _currentTenant = currentTenant;
        _seedExecutor = seedExecutor;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<TenantDbMigrationExecutionResult> ExecuteAsync(
        TenantDbMigrationRequestedEto request,
        CancellationToken cancellationToken = default)
    {
        var requestedService = NormalizeServiceName(request.ServiceName);
        var hostService = NormalizeServiceName(_options.ServiceName);

        if (!string.IsNullOrWhiteSpace(hostService) && !string.Equals(hostService, requestedService, StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogInformation(
                "Skip db migration request {RequestId} because target service {RequestedService} does not match host service {HostService}.",
                request.RequestId,
                requestedService,
                hostService);

            return new TenantDbMigrationExecutionResult { Skipped = true };
        }

        await _tenantRuntimeConfigProvider.InvalidateAsync(request.TenantId, request.TenantName, cancellationToken);
        var snapshot = await _tenantRuntimeConfigProvider.GetAsync(request.TenantId, request.TenantName, cancellationToken);
        var targetConnection = snapshot.GetConnectionOrDefault(requestedService, ConnectionStrings.DefaultConnectionStringName);

        await EnsureDatabaseExistsAsync(targetConnection, cancellationToken);

        var db = new SqlSugarClient(new ConnectionConfig
        {
            ConfigId = targetConnection.Name,
            ConnectionString = targetConnection.ConnectionString,
            DbType = targetConnection.DbType,
            IsAutoCloseConnection = true
        });

        // Ensure tenant database exists before initializing migration metadata tables.
        db.CodeFirst.InitTables<DbMigrationHistoryRecord, DbSeedHistoryRecord>();

        if (await IsRequestAlreadyProcessedAsync(db, request, requestedService))
        {
            _logger.LogWarning(
                "Skip tenant db migration because request has already been processed. requestId={RequestId}, tenantId={TenantId}, service={ServiceName}",
                request.RequestId,
                request.TenantId,
                requestedService);

            await _eventPublisher.PublishAsync(new TenantDbMigrationProgressEto
            {
                RequestId = request.RequestId,
                TenantId = request.TenantId,
                ServiceName = requestedService,
                Stage = "duplicate",
                Message = "Duplicate migration request ignored because request history already exists."
            }, onUnitOfWorkComplete: false, cancellationToken: cancellationToken);

            return new TenantDbMigrationExecutionResult
            {
                Skipped = true
            };
        }

        var result = new TenantDbMigrationExecutionResult();

        await _eventPublisher.PublishAsync(new TenantDbMigrationProgressEto
        {
            RequestId = request.RequestId,
            TenantId = request.TenantId,
            ServiceName = requestedService,
            Stage = "started",
            Message = "Migration workflow started."
        }, onUnitOfWorkComplete: false, cancellationToken: cancellationToken);

        if (_options.EnableCodeFirst && ShouldRunCodeFirst(request.Mode))
        {
            await ApplyCodeFirstAsync(db, request, requestedService, cancellationToken);
        }

        if (_options.EnableScriptMigration && ShouldRunScript(request.Mode))
        {
            var scriptResult = await ApplyScriptsAsync(db, request, requestedService, cancellationToken);
            result.AppliedScriptCount = scriptResult.AppliedCount;
            result.CurrentVersion = scriptResult.LatestVersion;
        }

        if (_options.EnableDataSeed)
        {
            result.AppliedSeedCount = await ApplySeedsAsync(db, request, requestedService, cancellationToken);
        }

        result.CurrentVersion ??= NormalizeVersion(request.TargetVersion);
        result.CurrentVersion ??= await ResolveLatestVersionAsync(db, request.TenantId, requestedService);

        return result;
    }

    private async Task EnsureDatabaseExistsAsync(TenantRuntimeConnectionInfo targetConnection, CancellationToken cancellationToken)
    {
        if (targetConnection.DbType == DbType.PostgreSQL)
        {
            await EnsurePostgreSqlDatabaseExistsAsync(targetConnection, cancellationToken);
            return;
        }

        var db = new SqlSugarClient(new ConnectionConfig
        {
            ConfigId = targetConnection.Name,
            ConnectionString = targetConnection.ConnectionString,
            DbType = targetConnection.DbType,
            IsAutoCloseConnection = true
        });
        db.DbMaintenance.CreateDatabase();
    }

    private static async Task EnsurePostgreSqlDatabaseExistsAsync(TenantRuntimeConnectionInfo targetConnection, CancellationToken cancellationToken)
    {
        var builder = new DbConnectionStringBuilder
        {
            ConnectionString = targetConnection.ConnectionString
        };

        var databaseName = GetDatabaseName(builder);
        if (string.IsNullOrWhiteSpace(databaseName) || string.Equals(databaseName, "postgres", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        SetDatabaseName(builder, "postgres");
        var maintenanceDb = new SqlSugarClient(new ConnectionConfig
        {
            ConfigId = $"{targetConnection.Name}::maintenance",
            ConnectionString = builder.ConnectionString,
            DbType = DbType.PostgreSQL,
            IsAutoCloseConnection = true
        });

        var databaseLiteral = databaseName.Replace("'", "''");
        var exists = await maintenanceDb.Ado.GetScalarAsync($"SELECT 1 FROM pg_database WHERE datname = '{databaseLiteral}'");
        if (exists is not null && exists != DBNull.Value)
        {
            return;
        }

        var escapedDatabaseName = databaseName.Replace("\"", "\"\"");
        await maintenanceDb.Ado.ExecuteCommandAsync($"CREATE DATABASE \"{escapedDatabaseName}\"");
    }

    private static string? GetDatabaseName(DbConnectionStringBuilder builder)
    {
        if (builder.TryGetValue("Database", out var database))
        {
            return database?.ToString();
        }

        if (builder.TryGetValue("Initial Catalog", out var initialCatalog))
        {
            return initialCatalog?.ToString();
        }

        return null;
    }

    private static void SetDatabaseName(DbConnectionStringBuilder builder, string databaseName)
    {
        if (builder.ContainsKey("Database"))
        {
            builder["Database"] = databaseName;
            return;
        }

        if (builder.ContainsKey("Initial Catalog"))
        {
            builder["Initial Catalog"] = databaseName;
            return;
        }

        builder["Database"] = databaseName;
    }

    private async Task ApplyCodeFirstAsync(
        ISqlSugarClient db,
        TenantDbMigrationRequestedEto request,
        string requestedService,
        CancellationToken cancellationToken)
    {
        var entityTypes = DiscoverEntityTypes(request.ModuleNames);
        var codeFirstSkipped = false;
        var existingTableCount = 0;

        if (entityTypes.Count > 0)
        {
            db.DbMaintenance.CreateDatabase();
            if (ShouldSkipCodeFirst(entityTypes, db, out existingTableCount))
            {
                codeFirstSkipped = true;
                _logger.LogInformation(
                    "Skip code-first because all target tables already exist. requestId={RequestId}, service={ServiceName}, tableCount={TableCount}",
                    request.RequestId,
                    requestedService,
                    existingTableCount);
            }
            else
            {
                db.CodeFirst.InitTables(entityTypes.ToArray());
            }
        }

        await db.Insertable(new DbMigrationHistoryRecord
        {
            Id = Guid.NewGuid(),
            TenantId = request.TenantId,
            ServiceName = requestedService,
            MigrationType = DbMigrationMode.CodeFirst,
            ModuleName = request.ModuleNames.Count == 0 ? null : string.Join(',', request.ModuleNames),
            Version = NormalizeVersion(request.TargetVersion) ?? DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss"),
            RequestId = request.RequestId,
            AppliedAt = DateTime.UtcNow
        }).ExecuteCommandAsync();

        await _eventPublisher.PublishAsync(new TenantDbMigrationProgressEto
        {
            RequestId = request.RequestId,
            TenantId = request.TenantId,
            ServiceName = requestedService,
            Stage = "code-first",
            Message = codeFirstSkipped
                ? $"Code-first skipped because all {existingTableCount} tables already exist."
                : $"Code-first applied with {entityTypes.Count} entities."
        }, onUnitOfWorkComplete: false, cancellationToken: cancellationToken);
    }

    private async Task<(int AppliedCount, string? LatestVersion)> ApplyScriptsAsync(
        ISqlSugarClient db,
        TenantDbMigrationRequestedEto request,
        string requestedService,
        CancellationToken cancellationToken)
    {
        var appliedCount = 0;
        string? latestVersion = null;
        foreach (var scriptPath in ResolveScriptFiles(requestedService))
        {
            var scriptName = Path.GetFileName(scriptPath);
            var script = await File.ReadAllTextAsync(scriptPath, cancellationToken);
            if (string.IsNullOrWhiteSpace(script))
            {
                continue;
            }

            var scriptHash = ComputeSha256(script);
            var alreadyApplied = await db.Queryable<DbMigrationHistoryRecord>()
                .AnyAsync(x =>
                    x.TenantId == request.TenantId &&
                    x.ServiceName == requestedService &&
                    x.MigrationType == DbMigrationMode.Script &&
                    x.ScriptHash == scriptHash);
            if (alreadyApplied)
            {
                continue;
            }

            db.Ado.ExecuteCommand(script);
            await db.Insertable(new DbMigrationHistoryRecord
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                ServiceName = requestedService,
                MigrationType = DbMigrationMode.Script,
                ModuleName = ResolveModuleNameByPath(scriptPath, requestedService),
                Version = ParseVersion(scriptName),
                ScriptName = scriptName,
                ScriptHash = scriptHash,
                RequestId = request.RequestId,
                AppliedAt = DateTime.UtcNow
            }).ExecuteCommandAsync();

            appliedCount++;
            latestVersion = ParseVersion(scriptName);
        }

        await _eventPublisher.PublishAsync(new TenantDbMigrationProgressEto
        {
            RequestId = request.RequestId,
            TenantId = request.TenantId,
            ServiceName = requestedService,
            Stage = "script",
            Message = $"Script migration completed, applied {appliedCount} scripts."
        }, onUnitOfWorkComplete: false, cancellationToken: cancellationToken);

        return (appliedCount, latestVersion);
    }

    private async Task<int> ApplySeedsAsync(
        ISqlSugarClient db,
        TenantDbMigrationRequestedEto request,
        string requestedService,
        CancellationToken cancellationToken)
    {
        var dataSeedOptions = _serviceProvider.GetRequiredService<IOptions<AbpDataSeedOptions>>().Value;
        var contributorTypes = dataSeedOptions.Contributors
            .Distinct()
            .Where(type => ShouldIncludeByModules(type, request.ModuleNames))
            .ToList();

        var appliedCount = 0;
        foreach (var contributorType in contributorTypes)
        {
            var contributorTypeName = contributorType.FullName ?? contributorType.Name;
            var exists = await db.Queryable<DbSeedHistoryRecord>()
                .AnyAsync(x =>
                    x.TenantId == request.TenantId &&
                    x.ServiceName == requestedService &&
                    x.ContributorType == contributorTypeName);
            if (exists)
            {
                continue;
            }

            var contributor = _serviceProvider.GetRequiredService(contributorType) as IDataSeedContributor;
            if (contributor is null)
            {
                continue;
            }

            using (_currentTenant.Change(request.TenantId, request.TenantName))
            {
                await _seedExecutor.ExecuteAsync([contributor], new DataSeedContext(), cancellationToken);
            }

            await db.Insertable(new DbSeedHistoryRecord
            {
                Id = Guid.NewGuid(),
                TenantId = request.TenantId,
                ServiceName = requestedService,
                ContributorType = contributorTypeName,
                ModuleName = ResolveModuleNameByType(contributorType),
                RequestId = request.RequestId,
                AppliedAt = DateTime.UtcNow
            }).ExecuteCommandAsync();

            appliedCount++;
        }

        await _eventPublisher.PublishAsync(new TenantDbMigrationProgressEto
        {
            RequestId = request.RequestId,
            TenantId = request.TenantId,
            ServiceName = requestedService,
            Stage = "seed",
            Message = $"Data seed completed, applied {appliedCount} contributors."
        }, onUnitOfWorkComplete: false, cancellationToken: cancellationToken);

        return appliedCount;
    }

    private List<Type> DiscoverEntityTypes(List<string> moduleNames)
    {
        var assemblyNames = _options.EntityAssemblies
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var assemblies = new List<Assembly>();
        foreach (var assemblyName in assemblyNames)
        {
            try
            {
                assemblies.Add(Assembly.Load(assemblyName));
            }
            catch
            {
                // ignore loading failures for optional assemblies
            }
        }

        if (assemblies.Count == 0)
        {
            assemblies.AddRange(AppDomain.CurrentDomain.GetAssemblies().Where(x => !x.IsDynamic));
        }

        return assemblies
            .Distinct()
            .SelectMany(a => a.GetTypes())
            .Where(t => t.IsClass && !t.IsAbstract)
            .Where(t => t.GetCustomAttribute<SugarTable>() != null)
            .Where(t => t.GetCustomAttribute<SplitTableAttribute>() == null)
            .Where(t => ShouldIncludeByModules(t, moduleNames))
            .ToList();
    }

    private IEnumerable<string> ResolveScriptFiles(string serviceName)
    {
        var root = string.IsNullOrWhiteSpace(_options.ScriptRootPath)
            ? "dbmigrations"
            : _options.ScriptRootPath;

        var servicePath = Path.Combine(root, serviceName);
        var targetPath = Directory.Exists(servicePath) ? servicePath : root;

        if (!Directory.Exists(targetPath))
        {
            return [];
        }

        return Directory.GetFiles(targetPath, "*.sql", SearchOption.AllDirectories)
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static bool ShouldRunCodeFirst(string mode)
    {
        return string.Equals(mode, DbMigrationMode.All, StringComparison.OrdinalIgnoreCase)
               || string.Equals(mode, DbMigrationMode.CodeFirst, StringComparison.OrdinalIgnoreCase);
    }

    private static bool ShouldRunScript(string mode)
    {
        return string.Equals(mode, DbMigrationMode.All, StringComparison.OrdinalIgnoreCase)
               || string.Equals(mode, DbMigrationMode.Script, StringComparison.OrdinalIgnoreCase);
    }

    private static bool ShouldIncludeByModules(Type type, IReadOnlyCollection<string> moduleNames)
    {
        if (moduleNames.Count == 0)
        {
            return true;
        }

        var fullName = type.FullName ?? string.Empty;
        return moduleNames.Any(module =>
            !string.IsNullOrWhiteSpace(module) &&
            fullName.Contains(module.Trim(), StringComparison.OrdinalIgnoreCase));
    }

    private static bool ShouldSkipCodeFirst(IReadOnlyCollection<Type> entityTypes, ISqlSugarClient db, out int existingTableCount)
    {
        existingTableCount = 0;
        var hasMissingTable = false;

        foreach (var entityType in entityTypes)
        {
            var tableName = db.EntityMaintenance.GetEntityInfo(entityType).DbTableName;
            if (string.IsNullOrWhiteSpace(tableName))
            {
                continue;
            }

            if (db.DbMaintenance.IsAnyTable(tableName, false))
            {
                existingTableCount++;
            }
            else
            {
                hasMissingTable = true;
            }
        }

        return existingTableCount > 0 && !hasMissingTable;
    }

    private static string? ResolveModuleNameByType(Type type)
    {
        var namespaceValue = type.Namespace;
        if (string.IsNullOrWhiteSpace(namespaceValue))
        {
            return null;
        }

        var segments = namespaceValue.Split('.', StringSplitOptions.RemoveEmptyEntries);
        if (segments.Length < 2)
        {
            return namespaceValue;
        }

        return string.Join('.', segments.Take(2));
    }

    private static string? ResolveModuleNameByPath(string scriptPath, string serviceName)
    {
        var normalized = scriptPath.Replace('\\', '/');
        var marker = $"/{serviceName}/";
        var index = normalized.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
        {
            return null;
        }

        var tail = normalized[(index + marker.Length)..];
        var folder = tail.Split('/', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
        return string.IsNullOrWhiteSpace(folder) ? null : folder;
    }

    private static string ParseVersion(string fileName)
    {
        var match = VersionPattern.Match(fileName);
        if (!match.Success)
        {
            return DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss");
        }

        return match.Groups["version"].Value.Replace('_', '.');
    }

    private static string ComputeSha256(string content)
    {
        using var sha = SHA256.Create();
        var bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(content));
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static async Task<bool> IsRequestAlreadyProcessedAsync(
        ISqlSugarClient db,
        TenantDbMigrationRequestedEto request,
        string serviceName)
    {
        if (request.RequestId == Guid.Empty)
        {
            return false;
        }

        var hasMigrationRecord = await db.Queryable<DbMigrationHistoryRecord>()
            .AnyAsync(x =>
                x.RequestId == request.RequestId &&
                x.TenantId == request.TenantId &&
                x.ServiceName == serviceName);
        if (hasMigrationRecord)
        {
            return true;
        }

        return await db.Queryable<DbSeedHistoryRecord>()
            .AnyAsync(x =>
                x.RequestId == request.RequestId &&
                x.TenantId == request.TenantId &&
                x.ServiceName == serviceName);
    }

    private static async Task<string?> ResolveLatestVersionAsync(
        ISqlSugarClient db,
        Guid? tenantId,
        string serviceName)
    {
        return await db.Queryable<DbMigrationHistoryRecord>()
            .Where(x =>
                x.TenantId == tenantId &&
                x.ServiceName == serviceName &&
                x.Version != null)
            .OrderBy(x => x.AppliedAt, OrderByType.Desc)
            .Select(x => x.Version)
            .FirstAsync();
    }

    private static string? NormalizeVersion(string? version)
    {
        return string.IsNullOrWhiteSpace(version)
            ? null
            : version.Trim();
    }

    private static string NormalizeServiceName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        return value.Trim().ToLowerInvariant();
    }
}
