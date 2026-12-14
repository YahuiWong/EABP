using System.Collections.Concurrent;
using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlSugar;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Threading;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.SqlSugarCore
{
    /// <summary>
    /// SqlSugar数据库上下文工厂类
    /// 负责创建和配置SqlSugar客户端实例
    /// </summary>
    public class SqlSugarDbContextFactory : ISqlSugarDbContext
    {
        private static readonly ConcurrentDictionary<string, byte> SqliteRuntimeOptionInitialized = new(StringComparer.OrdinalIgnoreCase);
        /// <summary>
        /// SqlSugar客户端实例
        /// </summary>
        public ISqlSugarClient SqlSugarClient { get; private set; }

        /// <summary>
        /// 延迟服务提供者
        /// </summary>
        private IAbpLazyServiceProvider LazyServiceProvider { get; }

        /// <summary>
        /// 租户配置包装器
        /// </summary>
        private ITenantRuntimeConfigProvider TenantRuntimeConfigProvider =>
            LazyServiceProvider.LazyGetRequiredService<ITenantRuntimeConfigProvider>();

        /// <summary>
        /// 数据库连接配置选项
        /// </summary>
        private DbConnOptions DbConnectionOptions =>
            LazyServiceProvider.LazyGetRequiredService<IOptions<DbConnOptions>>().Value;

        /// <summary>
        /// 序列化服务
        /// </summary>
        private ISerializeService SerializeService => 
            LazyServiceProvider.LazyGetRequiredService<ISerializeService>();

        /// <summary>
        /// SqlSugar上下文依赖项集合
        /// </summary>
        private IEnumerable<ISqlSugarDbContextDependencies> SqlSugarDbContextDependencies =>
            LazyServiceProvider.LazyGetRequiredService<IEnumerable<ISqlSugarDbContextDependencies>>();

        private ILogger<SqlSugarDbContextFactory> Logger =>
            LazyServiceProvider.LazyGetRequiredService<ILogger<SqlSugarDbContextFactory>>();

        /// <summary>
        /// 构造函数
        /// </summary>
        /// <param name="lazyServiceProvider">延迟服务提供者</param>
        public SqlSugarDbContextFactory(IAbpLazyServiceProvider lazyServiceProvider)
        {
            LazyServiceProvider = lazyServiceProvider;

            var runtimeConfig = AsyncHelper.RunSync(() => TenantRuntimeConfigProvider.GetAsync());
            var connectionConfigs = BuildConnectionConfigs(runtimeConfig);

            SqlSugarClient = new SqlSugarClient(connectionConfigs);

            ConfigureDbAop(SqlSugarClient);
            ConfigureSqliteRuntimeOptions(connectionConfigs);
        }

        /// <summary>
        /// 配置数据库AOP操作
        /// </summary>
        /// <param name="sqlSugarClient">SqlSugar客户端实例</param>
        protected virtual void ConfigureDbAop(ISqlSugarClient sqlSugarClient)
        {
            Action<string, SugarParameter[]> onLogExecuting = null;
            Action<string, SugarParameter[]> onLogExecuted = null;
            Action<object, DataFilterModel> dataExecuting = null;
            Action<object, DataAfterModel> dataExecuted = null;
            Action<ISqlSugarClient> onClientConfig = null;

            foreach (var dependency in SqlSugarDbContextDependencies.OrderBy(x => x.ExecutionOrder))
            {
                onLogExecuting += dependency.OnLogExecuting;
                onLogExecuted += dependency.OnLogExecuted;
                dataExecuting += dependency.DataExecuting;
                dataExecuted += dependency.DataExecuted;
                onClientConfig += dependency.OnSqlSugarClientConfig;
            }

            onClientConfig?.Invoke(sqlSugarClient);

            sqlSugarClient.Aop.OnLogExecuting = onLogExecuting;
            sqlSugarClient.Aop.OnLogExecuted = onLogExecuted;
            sqlSugarClient.Aop.DataExecuting = dataExecuting;
            sqlSugarClient.Aop.DataExecuted = dataExecuted;
        }

        public virtual ISqlSugarClient GetConnectionClient(string? connectionName = null)
        {
            var normalizedConnectionName = string.IsNullOrWhiteSpace(connectionName)
                ? ConnectionStrings.DefaultConnectionStringName
                : connectionName.Trim();

            var tenant = SqlSugarClient.AsTenant();

            foreach (var candidate in ResolveConnectionCandidates(normalizedConnectionName))
            {
                if (tenant.IsAnyConnection(candidate))
                {
                    return tenant.GetConnectionScope(candidate);
                }
            }

            throw new InvalidOperationException("No available database connection found in SqlSugar tenant configuration.");
        }

        protected virtual IReadOnlyList<string> ResolveConnectionCandidates(string normalizedConnectionName)
        {
            var candidates = new List<string>();
            var serviceName = NormalizeServiceName(DbConnectionOptions.ServiceName);
            var isDefault = string.Equals(
                normalizedConnectionName,
                ConnectionStrings.DefaultConnectionStringName,
                StringComparison.OrdinalIgnoreCase);

            if (!string.IsNullOrWhiteSpace(serviceName))
            {
                candidates.Add(BuildServiceScopedConnectionName(serviceName, normalizedConnectionName));
            }

            candidates.Add(normalizedConnectionName);

            if (!isDefault)
            {
                if (!string.IsNullOrWhiteSpace(serviceName))
                {
                    candidates.Add(BuildServiceScopedConnectionName(serviceName, ConnectionStrings.DefaultConnectionStringName));
                }

                candidates.Add(ConnectionStrings.DefaultConnectionStringName);
            }

            return candidates
                .Where(x => !string.IsNullOrWhiteSpace(x))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static string BuildServiceScopedConnectionName(string serviceName, string connectionName)
        {
            return $"{serviceName}::{connectionName}";
        }

        private static string? NormalizeServiceName(string? serviceName)
        {
            return string.IsNullOrWhiteSpace(serviceName)
                ? null
                : serviceName.Trim().ToLowerInvariant();
        }

        protected virtual List<ConnectionConfig> BuildConnectionConfigs(TenantRuntimeConfigSnapshot runtimeConfig)
        {
            var connectionConfigs = new List<ConnectionConfig>();
            foreach (var item in runtimeConfig.Connections.Values)
            {
                if (string.IsNullOrWhiteSpace(item.ConnectionString))
                {
                    continue;
                }

                connectionConfigs.Add(BuildConnectionConfig(item.Name, item.ConnectionString, item.DbType));
            }

            if (!connectionConfigs.Any(x => string.Equals(
                    x.ConfigId?.ToString(),
                    ConnectionStrings.DefaultConnectionStringName,
                    StringComparison.OrdinalIgnoreCase)))
            {
                connectionConfigs.Add(BuildConnectionConfig(
                    ConnectionStrings.DefaultConnectionStringName,
                    DbConnectionOptions.Url,
                    DbConnectionOptions.DbType ?? DbType.Sqlite));
            }

            return connectionConfigs;
        }

        protected virtual ConnectionConfig BuildConnectionConfig(string configId, string connectionString, DbType dbType)
        {
            var normalizedConfigId = string.IsNullOrWhiteSpace(configId)
                ? ConnectionStrings.DefaultConnectionStringName
                : configId.Trim();

            var normalizedConnectionString = dbType == DbType.Sqlite
                ? NormalizeSqliteConnectionString(connectionString)
                : connectionString;

            var connectionConfig = new ConnectionConfig
            {
                ConfigId = normalizedConfigId,
                DbType = dbType,
                ConnectionString = normalizedConnectionString,
                IsAutoCloseConnection = true,
                ConfigureExternalServices = CreateExternalServices(DbConnectionOptions)
            };

            if (string.Equals(normalizedConfigId, ConnectionStrings.DefaultConnectionStringName, StringComparison.OrdinalIgnoreCase))
            {
                connectionConfig.SlaveConnectionConfigs = BuildSlaveConnectionConfigs(DbConnectionOptions);
            }

            return connectionConfig;
        }

        private string NormalizeSqliteConnectionString(string connectionString)
        {
            var normalized = connectionString?.Trim() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(normalized))
            {
                return normalized;
            }

            normalized = NormalizeSqliteDataSourcePath(normalized);

            if (!ContainsConnectionSetting(normalized, "Default Timeout"))
            {
                var timeoutSeconds = Math.Max(1, DbConnectionOptions.SqliteBusyTimeoutMs / 1000);
                normalized += $";Default Timeout={timeoutSeconds}";
            }

            return normalized;
        }

        private static string NormalizeSqliteDataSourcePath(string connectionString)
        {
            var parts = connectionString
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .ToList();

            for (var i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                var separatorIndex = part.IndexOf('=');
                if (separatorIndex <= 0)
                {
                    continue;
                }

                var key = part[..separatorIndex].Trim();
                if (!key.Equals("DataSource", StringComparison.OrdinalIgnoreCase) &&
                    !key.Equals("Data Source", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                var value = part[(separatorIndex + 1)..].Trim().Trim('"', (char)39);
                if (string.IsNullOrWhiteSpace(value) || System.IO.Path.IsPathRooted(value) || value == ":memory:")
                {
                    return connectionString;
                }

                var absolutePath = System.IO.Path.GetFullPath(value, Directory.GetCurrentDirectory());
                parts[i] = $"{key}={absolutePath}";
                return string.Join(';', parts);
            }

            return connectionString;
        }

        private static bool ContainsConnectionSetting(string connectionString, string key)
        {
            return connectionString
                .Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Any(part => part.StartsWith($"{key}=", StringComparison.OrdinalIgnoreCase));
        }

        private void ConfigureSqliteRuntimeOptions(IEnumerable<ConnectionConfig> connectionConfigs)
        {
            var sqliteConfigs = connectionConfigs.Where(x => x.DbType == DbType.Sqlite).ToList();
            if (sqliteConfigs.Count == 0)
            {
                return;
            }

            var busyTimeout = Math.Max(1000, DbConnectionOptions.SqliteBusyTimeoutMs);
            var tenant = SqlSugarClient.AsTenant();

            foreach (var config in sqliteConfigs)
            {
                var configId = config.ConfigId?.ToString();
                if (string.IsNullOrWhiteSpace(configId) || !tenant.IsAnyConnection(configId))
                {
                    continue;
                }

                var connectionString = config.ConnectionString ?? string.Empty;
                var initializedKey = $"{configId}|{connectionString}";

                try
                {
                    if (!SqliteRuntimeOptionInitialized.TryAdd(initializedKey, 0))
                    {
                        continue;
                    }

                    var db = tenant.GetConnectionScope(configId);
                    if (DbConnectionOptions.SqliteEnableWal)
                    {
                        db.Ado.ExecuteCommand("PRAGMA journal_mode=WAL;");
                    }

                    if (DbConnectionOptions.SqliteSynchronousNormal)
                    {
                        db.Ado.ExecuteCommand("PRAGMA synchronous=NORMAL;");
                    }

                    db.Ado.ExecuteCommand($"PRAGMA busy_timeout={busyTimeout};");
                }
                catch (Exception ex)
                {
                    Logger.LogWarning(ex, "Failed to apply SQLite runtime options for connection {ConfigId}.", configId);
                }
            }
        }

        private List<SlaveConnectionConfig> BuildSlaveConnectionConfigs(DbConnOptions dbConnOptions)
        {
            var slaveConfigs = new List<SlaveConnectionConfig>();

            if (!dbConnOptions.EnabledReadWrite)
            {
                return slaveConfigs;
            }

            if (dbConnOptions.ReadUrl is null || dbConnOptions.ReadUrl.Count == 0)
            {
                throw new ArgumentException("启用读写分离但未配置读库连接字符串");
            }

            slaveConfigs.AddRange(dbConnOptions.ReadUrl.Select(url =>
                new SlaveConnectionConfig { ConnectionString = url }));

            return slaveConfigs;
        }

        private ConfigureExternalServices CreateExternalServices(DbConnOptions dbConnOptions)
        {
            return new ConfigureExternalServices
            {
                SerializeService = SerializeService,
                EntityNameService = (type, entity) =>
                {
                    if (dbConnOptions.EnableUnderLine && !entity.DbTableName.Contains('_'))
                    {
                        entity.DbTableName = UtilMethods.ToUnderLine(entity.DbTableName);
                    }
                },
                EntityService = (propertyInfo, columnInfo) =>
                {
                    if (new NullabilityInfoContext().Create(propertyInfo).WriteState is NullabilityState.Nullable)
                    {
                        columnInfo.IsNullable = true;
                    }

                    if (columnInfo.IsPrimarykey == false && propertyInfo.PropertyType.IsGenericType &&
                        propertyInfo.PropertyType.GetGenericTypeDefinition() == typeof(Nullable<>))
                    {
                        columnInfo.IsNullable = true;
                    }

                    if (columnInfo.IsPrimarykey == false && new NullabilityInfoContext()
                            .Create(propertyInfo).WriteState is NullabilityState.Nullable)
                    {
                        columnInfo.IsNullable = true;
                    }

                    if (dbConnOptions.EnableUnderLine && !columnInfo.IsIgnore
                                                 && !columnInfo.DbColumnName.Contains('_'))
                    {
                        columnInfo.DbColumnName = UtilMethods.ToUnderLine(columnInfo.DbColumnName);
                    }

                    Action<PropertyInfo, EntityColumnInfo> entityService = null;
                    foreach (var dependency in SqlSugarDbContextDependencies.OrderBy(x => x.ExecutionOrder))
                    {
                        entityService += dependency.EntityService;
                    }

                    entityService?.Invoke(propertyInfo, columnInfo);
                }
            };
        }

        /// <summary>
        /// 备份数据库
        /// </summary>
        public virtual void BackupDataBase()
        {
            const string backupDirectory = "database_backup";
            var defaultClient = GetConnectionClient(ConnectionStrings.DefaultConnectionStringName);
            var fileName = $"{DateTime.Now:yyyyMMdd_HHmmss}_{defaultClient.Ado.Connection.Database}";
            
            Directory.CreateDirectory(backupDirectory);

            switch (DbConnectionOptions.DbType)
            {
                case DbType.MySql:
                    defaultClient.DbMaintenance.BackupDataBase(
                        defaultClient.Ado.Connection.Database,
                        Path.Combine(backupDirectory, $"{fileName}.sql"));
                    break;

                case DbType.Sqlite:
                    defaultClient.DbMaintenance.BackupDataBase(
                        null, 
                        $"{fileName}.db");
                    break;

                case DbType.SqlServer:
                    defaultClient.DbMaintenance.BackupDataBase(
                        defaultClient.Ado.Connection.Database,
                        Path.Combine(backupDirectory, $"{fileName}.bak"));
                    break;

                default:
                    throw new NotImplementedException($"数据库类型 {DbConnectionOptions.DbType} 的备份操作尚未实现");
            }
        }
    }
}
