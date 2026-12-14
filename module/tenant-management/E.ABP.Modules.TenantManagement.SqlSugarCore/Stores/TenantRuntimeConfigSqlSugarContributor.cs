using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.TenantManagement.Domain.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SqlSugar;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.TenantManagement.SqlSugarCore.Stores;

public class TenantRuntimeConfigSqlSugarContributor : ITenantRuntimeConfigContributor, ITransientDependency
{
    private readonly ILogger<TenantRuntimeConfigSqlSugarContributor> _logger;
    private readonly IConfiguration _configuration;

    public TenantRuntimeConfigSqlSugarContributor(
        ILogger<TenantRuntimeConfigSqlSugarContributor> logger,
        IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public async Task ContributeAsync(TenantRuntimeConfigBuildContext context, CancellationToken cancellationToken = default)
    {
        if (!context.Connections.TryGetValue(ConnectionStrings.DefaultConnectionStringName, out var defaultConnection))
        {
            return;
        }

        var tenantId = context.TenantId ?? Guid.Empty;
        try
        {
            var storeConnection = ResolveStoreConnection(defaultConnection);
            _logger.LogInformation(
                "Loading tenant runtime config from store for tenant {TenantId}. storeDbType={DbType}",
                tenantId,
                storeConnection.DbType);

            var db = new SqlSugarClient(new ConnectionConfig
            {
                ConfigId = ConnectionStrings.DefaultConnectionStringName,
                ConnectionString = storeConnection.ConnectionString,
                DbType = storeConnection.DbType,
                IsAutoCloseConnection = true
            });

            var connectionConfigs = await db.Queryable<TenantConnectionConfig>()
                .Where(x => x.TenantId == tenantId && x.IsEnabled)
                .ToListAsync();

            foreach (var item in connectionConfigs)
            {
                var targetDbType = defaultConnection.DbType;
                if (!string.IsNullOrWhiteSpace(item.DbType) &&
                    Enum.TryParse<DbType>(item.DbType, true, out var parsedDbType))
                {
                    targetDbType = parsedDbType;
                }

                context.AddOrUpdateConnection(new TenantRuntimeConnectionInfo
                {
                    Name = BuildRuntimeConnectionName(item.ServiceName, item.ConnectionName),
                    ConnectionString = item.ConnectionString,
                    DbType = targetDbType
                });
            }

            _logger.LogInformation(
                "Tenant runtime config loaded {ConnectionCount} connection overrides for tenant {TenantId}.",
                connectionConfigs.Count,
                tenantId);

            var options = await db.Queryable<TenantRuntimeOption>()
                .Where(x => x.TenantId == tenantId && x.IsEnabled)
                .ToListAsync();

            foreach (var item in options)
            {
                var optionKey = string.IsNullOrWhiteSpace(item.OptionGroup)
                    ? item.OptionKey
                    : $"{item.OptionGroup}:{item.OptionKey}";
                context.AddOrUpdateOption(optionKey, item.OptionValue);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Tenant runtime config contribution skipped due to query failure. TenantId: {TenantId}", tenantId);
        }
    }

    private TenantRuntimeConnectionInfo ResolveStoreConnection(TenantRuntimeConnectionInfo fallbackConnection)
    {
        var section = _configuration.GetSection("TenantRuntimeConfigStore");
        var connectionString = section["ConnectionString"];
        var dbTypeLiteral = section["DbType"];

        var dbType = fallbackConnection.DbType;
        if (!string.IsNullOrWhiteSpace(dbTypeLiteral) &&
            Enum.TryParse<DbType>(dbTypeLiteral, true, out var parsedDbType))
        {
            dbType = parsedDbType;
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return new TenantRuntimeConnectionInfo
            {
                Name = "TenantRuntimeConfigStore",
                ConnectionString = fallbackConnection.ConnectionString,
                DbType = dbType
            };
        }

        return new TenantRuntimeConnectionInfo
        {
            Name = "TenantRuntimeConfigStore",
            ConnectionString = connectionString.Trim(),
            DbType = dbType
        };
    }

    private static string BuildRuntimeConnectionName(string? serviceName, string connectionName)
    {
        var normalizedConnectionName = string.IsNullOrWhiteSpace(connectionName)
            ? ConnectionStrings.DefaultConnectionStringName
            : connectionName.Trim();

        if (string.IsNullOrWhiteSpace(serviceName))
        {
            return normalizedConnectionName;
        }

        return $"{serviceName.Trim().ToLowerInvariant()}::{normalizedConnectionName}";
    }
}
