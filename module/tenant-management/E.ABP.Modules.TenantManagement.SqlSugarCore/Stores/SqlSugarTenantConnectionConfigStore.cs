using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.TenantManagement.Domain.Models;
using E.ABP.Modules.TenantManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.TenantManagement.SqlSugarCore.Stores;

public class SqlSugarTenantConnectionConfigStore : ITenantConnectionConfigStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarTenantConnectionConfigStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<TenantConnectionConfig>> GetListAsync(
        Guid tenantId,
        string? serviceName = null,
        string? connectionName = null,
        bool? isEnabled = null)
    {
        var normalizedServiceName = NormalizeServiceName(serviceName);

        return await _dbContext.SqlSugarClient.Queryable<TenantConnectionConfig>()
            .Where(x => x.TenantId == tenantId)
            .WhereIF(!string.IsNullOrWhiteSpace(normalizedServiceName), x => x.ServiceName == normalizedServiceName)
            .WhereIF(!string.IsNullOrWhiteSpace(connectionName), x => x.ConnectionName.Contains(connectionName!.Trim()))
            .WhereIF(isEnabled.HasValue, x => x.IsEnabled == isEnabled!.Value)
            .OrderBy(x => x.ServiceName, OrderByType.Asc)
            .OrderBy(x => x.ConnectionName)
            .ToListAsync();
    }

    public async Task<TenantConnectionConfig?> FindByIdAsync(Guid id)
    {
        return await _dbContext.SqlSugarClient.Queryable<TenantConnectionConfig>()
            .FirstAsync(x => x.Id == id);
    }

    public async Task<TenantConnectionConfig?> FindByTenantAndNameAsync(Guid tenantId, string connectionName, string? serviceName = null)
    {
        var normalized = connectionName.Trim();
        var normalizedServiceName = NormalizeServiceName(serviceName);
        return await _dbContext.SqlSugarClient.Queryable<TenantConnectionConfig>()
            .FirstAsync(x =>
                x.TenantId == tenantId &&
                x.ConnectionName == normalized &&
                x.ServiceName == normalizedServiceName);
    }

    public async Task<TenantConnectionConfig> InsertAsync(TenantConnectionConfig entity)
    {
        Normalize(entity);
        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return entity;
    }

    public async Task<TenantConnectionConfig> UpdateAsync(TenantConnectionConfig entity)
    {
        Normalize(entity);
        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return entity;
    }

    public Task DeleteAsync(Guid id)
    {
        return _dbContext.SqlSugarClient.Deleteable<TenantConnectionConfig>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync();
    }

    private static void Normalize(TenantConnectionConfig entity)
    {
        entity.ServiceName = NormalizeServiceName(entity.ServiceName);
        entity.ConnectionName = entity.ConnectionName.Trim();
        entity.ConnectionString = entity.ConnectionString.Trim();
        entity.DbType = string.IsNullOrWhiteSpace(entity.DbType) ? null : entity.DbType.Trim();
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? null : entity.Description.Trim();
    }

    private static string? NormalizeServiceName(string? serviceName)
    {
        return string.IsNullOrWhiteSpace(serviceName) ? null : serviceName.Trim().ToLowerInvariant();
    }
}
