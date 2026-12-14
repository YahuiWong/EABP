using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.SaasManagement.Domain.Models;
using E.ABP.Modules.SaasManagement.Domain.Repositories;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.SaasManagement.SqlSugarCore.Stores;

public class SqlSugarTenantUsageStore : ITenantUsageStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarTenantUsageStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task UpsertAsync(TenantUsage entity)
    {
        entity.LastReportTime = DateTime.UtcNow;
        var existing = await _dbContext.SqlSugarClient.Queryable<TenantUsage>()
            .FirstAsync(x => x.TenantId == entity.TenantId);

        if (existing is null)
        {
            await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
            return;
        }

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
    }

    public async Task<TenantUsage?> FindByTenantIdAsync(Guid tenantId)
    {
        return await _dbContext.SqlSugarClient.Queryable<TenantUsage>()
            .FirstAsync(x => x.TenantId == tenantId);
    }
}
