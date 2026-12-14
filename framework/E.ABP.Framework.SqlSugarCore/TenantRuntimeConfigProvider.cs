using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlSugar;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.MultiTenancy;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.SqlSugarCore;

public class TenantRuntimeConfigProvider : ITenantRuntimeConfigProvider, ITransientDependency
{
    private readonly ICurrentTenant _currentTenant;
    private readonly ITenantStore _tenantStore;
    private readonly IMemoryCache _memoryCache;
    private readonly IDistributedCache _distributedCache;
    private readonly IEnumerable<ITenantRuntimeConfigContributor> _contributors;
    private readonly DbConnOptions _dbConnOptions;
    private readonly TenantRuntimeConfigCacheOptions _cacheOptions;
    private readonly ILogger<TenantRuntimeConfigProvider> _logger;

    private static readonly Dictionary<string, SemaphoreSlim> BuildLocks = new(StringComparer.OrdinalIgnoreCase);
    private static readonly object BuildLockGuard = new();

    public TenantRuntimeConfigProvider(
        ICurrentTenant currentTenant,
        ITenantStore tenantStore,
        IMemoryCache memoryCache,
        IDistributedCache distributedCache,
        IEnumerable<ITenantRuntimeConfigContributor> contributors,
        IOptions<DbConnOptions> dbConnOptions,
        IOptions<TenantRuntimeConfigCacheOptions> cacheOptions,
        ILogger<TenantRuntimeConfigProvider> logger)
    {
        _currentTenant = currentTenant;
        _tenantStore = tenantStore;
        _memoryCache = memoryCache;
        _distributedCache = distributedCache;
        _contributors = contributors;
        _dbConnOptions = dbConnOptions.Value;
        _cacheOptions = cacheOptions.Value;
        _logger = logger;
    }

    public async Task<TenantRuntimeConfigSnapshot> GetAsync(
        Guid? tenantId = null,
        string? tenantName = null,
        CancellationToken cancellationToken = default)
    {
        var tenantConfiguration = await ResolveTenantConfigurationAsync(tenantId, tenantName);
        var cacheKey = BuildCacheKey(tenantConfiguration);

        if (_memoryCache.TryGetValue<TenantRuntimeConfigSnapshot>(cacheKey, out var memorySnapshot)
            && memorySnapshot is not null)
        {
            return memorySnapshot;
        }

        var cachedString = await _distributedCache.GetStringAsync(cacheKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(cachedString))
        {
            var distributedSnapshot = JsonSerializer.Deserialize<TenantRuntimeConfigSnapshot>(cachedString);
            if (distributedSnapshot is not null)
            {
                SetLocalCache(cacheKey, distributedSnapshot);
                return distributedSnapshot;
            }
        }

        var buildLock = GetLock(cacheKey);
        await buildLock.WaitAsync(cancellationToken);
        try
        {
            if (_memoryCache.TryGetValue<TenantRuntimeConfigSnapshot>(cacheKey, out memorySnapshot)
                && memorySnapshot is not null)
            {
                return memorySnapshot;
            }

            cachedString = await _distributedCache.GetStringAsync(cacheKey, cancellationToken);
            if (!string.IsNullOrWhiteSpace(cachedString))
            {
                var lockDistributedSnapshot = JsonSerializer.Deserialize<TenantRuntimeConfigSnapshot>(cachedString);
                if (lockDistributedSnapshot is not null)
                {
                    SetLocalCache(cacheKey, lockDistributedSnapshot);
                    return lockDistributedSnapshot;
                }
            }

            var snapshot = await BuildSnapshotAsync(tenantConfiguration, cancellationToken);
            await SetDistributedCacheAsync(cacheKey, snapshot, cancellationToken);
            SetLocalCache(cacheKey, snapshot);
            return snapshot;
        }
        finally
        {
            buildLock.Release();
        }
    }

    public async Task InvalidateAsync(
        Guid? tenantId = null,
        string? tenantName = null,
        CancellationToken cancellationToken = default)
    {
        if (tenantId.HasValue)
        {
            var directCacheKey = BuildCacheKey(tenantId.Value);
            _memoryCache.Remove(directCacheKey);
            await _distributedCache.RemoveAsync(directCacheKey, cancellationToken);
            return;
        }

        var tenantConfiguration = await ResolveTenantConfigurationAsync(tenantId, tenantName);
        var cacheKey = BuildCacheKey(tenantConfiguration);

        _memoryCache.Remove(cacheKey);
        await _distributedCache.RemoveAsync(cacheKey, cancellationToken);
    }

    private async Task<TenantRuntimeConfigSnapshot> BuildSnapshotAsync(
        TenantConfiguration tenantConfiguration,
        CancellationToken cancellationToken)
    {
        var defaultDbType = ResolveDbType(
            ConnectionStrings.DefaultConnectionStringName,
            tenantConfiguration.Name,
            _dbConnOptions.DbType ?? DbType.Sqlite);

        var connections = new Dictionary<string, TenantRuntimeConnectionInfo>(StringComparer.OrdinalIgnoreCase);
        foreach (var pair in tenantConfiguration.ConnectionStrings)
        {
            if (string.IsNullOrWhiteSpace(pair.Value))
            {
                continue;
            }

            var normalized = NormalizeConnectionName(pair.Key);
            if (string.IsNullOrWhiteSpace(normalized.Name))
            {
                continue;
            }

            connections[normalized.Name] = new TenantRuntimeConnectionInfo
            {
                Name = normalized.Name,
                ConnectionString = pair.Value,
                DbType = normalized.DbType ?? defaultDbType
            };
        }

        if (!connections.ContainsKey(ConnectionStrings.DefaultConnectionStringName))
        {
            connections[ConnectionStrings.DefaultConnectionStringName] = new TenantRuntimeConnectionInfo
            {
                Name = ConnectionStrings.DefaultConnectionStringName,
                ConnectionString = _dbConnOptions.Url ?? string.Empty,
                DbType = defaultDbType
            };
        }

        var runtimeOptions = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var context = new TenantRuntimeConfigBuildContext(
            tenantConfiguration.Id,
            tenantConfiguration.Name,
            connections,
            runtimeOptions);

        _logger.LogInformation(
            "Building tenant runtime config snapshot for tenant {TenantId}, contributors={ContributorCount}.",
            tenantConfiguration.Id,
            _contributors.Count());

        foreach (var contributor in _contributors)
        {
            await contributor.ContributeAsync(context, cancellationToken);
        }

        return new TenantRuntimeConfigSnapshot
        {
            TenantId = tenantConfiguration.Id,
            TenantName = tenantConfiguration.Name,
            Version = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            GeneratedAt = DateTimeOffset.UtcNow,
            Connections = new Dictionary<string, TenantRuntimeConnectionInfo>(connections, StringComparer.OrdinalIgnoreCase),
            RuntimeOptions = new Dictionary<string, string>(runtimeOptions, StringComparer.OrdinalIgnoreCase)
        };
    }

    private static (string Name, DbType? DbType) NormalizeConnectionName(string? source)
    {
        if (string.IsNullOrWhiteSpace(source))
        {
            return (ConnectionStrings.DefaultConnectionStringName, null);
        }

        var trimmed = source.Trim();
        var atIndex = trimmed.LastIndexOf('@');
        if (atIndex <= 0 || atIndex == trimmed.Length - 1)
        {
            return (trimmed, null);
        }

        var name = trimmed[..atIndex].Trim();
        var dbTypeLiteral = trimmed[(atIndex + 1)..].Trim();
        if (Enum.TryParse<DbType>(dbTypeLiteral, true, out var dbType))
        {
            return (name, dbType);
        }

        return (trimmed, null);
    }

    private DbType ResolveDbType(string connectionName, string tenantName, DbType defaultDbType)
    {
        if (string.Equals(connectionName, ConnectionStrings.DefaultConnectionStringName, StringComparison.OrdinalIgnoreCase))
        {
            var fromTenantName = NormalizeConnectionName(tenantName).DbType;
            return fromTenantName ?? defaultDbType;
        }

        var fromConnectionName = NormalizeConnectionName(connectionName).DbType;
        return fromConnectionName ?? defaultDbType;
    }

    private static SemaphoreSlim GetLock(string cacheKey)
    {
        lock (BuildLockGuard)
        {
            if (!BuildLocks.TryGetValue(cacheKey, out var semaphore))
            {
                semaphore = new SemaphoreSlim(1, 1);
                BuildLocks[cacheKey] = semaphore;
            }

            return semaphore;
        }
    }

    private void SetLocalCache(string cacheKey, TenantRuntimeConfigSnapshot snapshot)
    {
        _memoryCache.Set(cacheKey, snapshot, _cacheOptions.LocalCacheTtl);
    }

    private Task SetDistributedCacheAsync(string cacheKey, TenantRuntimeConfigSnapshot snapshot, CancellationToken cancellationToken)
    {
        var payload = JsonSerializer.Serialize(snapshot);
        return _distributedCache.SetStringAsync(
            cacheKey,
            payload,
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = _cacheOptions.DistributedCacheTtl
            },
            cancellationToken);
    }

    private async Task<TenantConfiguration> ResolveTenantConfigurationAsync(Guid? tenantId, string? tenantName)
    {
        if (!_dbConnOptions.EnabledSaasMultiTenancy)
        {
            var defaultConfiguration = await _tenantStore.FindAsync(ConnectionStrings.DefaultConnectionStringName);
            return defaultConfiguration ?? BuildDefaultTenantConfiguration();
        }

        if (tenantId.HasValue && tenantId.Value != Guid.Empty)
        {
            var byId = await _tenantStore.FindAsync(tenantId.Value);
            if (byId is not null)
            {
                return byId;
            }

            if (!string.IsNullOrWhiteSpace(tenantName))
            {
                var byName = await _tenantStore.FindAsync(tenantName.Trim());
                if (byName is not null)
                {
                    return byName;
                }
            }

            _logger.LogWarning(
                "Tenant configuration not found in tenant store for tenant {TenantId}. " +
                "Falling back to synthetic tenant configuration.",
                tenantId.Value);

            var fallbackName = string.IsNullOrWhiteSpace(tenantName)
                ? tenantId.Value.ToString("N")
                : tenantName.Trim();
            return BuildDefaultTenantConfiguration(tenantId.Value, fallbackName);
        }

        TenantConfiguration? configuration = null;
        if (configuration is null && !string.IsNullOrWhiteSpace(tenantName))
        {
            configuration = await _tenantStore.FindAsync(tenantName.Trim());
        }

        if (configuration is null && _currentTenant.Id.HasValue)
        {
            configuration = await _tenantStore.FindAsync(_currentTenant.Id.Value);
        }

        if (configuration is null && !string.IsNullOrWhiteSpace(_currentTenant.Name))
        {
            configuration = await _tenantStore.FindAsync(_currentTenant.Name);
        }

        if (configuration is not null)
        {
            return configuration;
        }

        if (configuration is null)
        {
            configuration = await _tenantStore.FindAsync(ConnectionStrings.DefaultConnectionStringName);
        }

        if (configuration is not null)
        {
            return configuration;
        }

        _logger.LogWarning("Tenant configuration not found in tenant store. Falling back to DbConnOptions default.");
        return BuildDefaultTenantConfiguration();
    }

    private TenantConfiguration BuildDefaultTenantConfiguration(Guid? tenantId = null, string? tenantName = null)
    {
        var normalizedName = string.IsNullOrWhiteSpace(tenantName)
            ? ConnectionStrings.DefaultConnectionStringName
            : tenantName.Trim();
        return new TenantConfiguration
        {
            Id = tenantId ?? Guid.Empty,
            Name = normalizedName,
            NormalizedName = normalizedName,
            ConnectionStrings = new ConnectionStrings
            {
                { ConnectionStrings.DefaultConnectionStringName, _dbConnOptions.Url }
            },
            IsActive = true
        };
    }

    private static string BuildCacheKey(TenantConfiguration tenantConfiguration)
    {
        return BuildCacheKey(tenantConfiguration.Id);
    }

    private static string BuildCacheKey(Guid tenantId)
    {
        return $"eabp:tenant-runtime-config:{tenantId:N}";
    }
}
