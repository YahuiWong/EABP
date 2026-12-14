using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.SaasManagement.Domain.Models;
using E.ABP.Modules.SaasManagement.Domain.Repositories;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.SaasManagement.SqlSugarCore.Stores;

public class SqlSugarTenantSubscriptionStore : ITenantSubscriptionStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarTenantSubscriptionStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task UpsertAsync(TenantSubscription entity)
    {
        Normalize(entity);
        var existing = await _dbContext.SqlSugarClient.Queryable<TenantSubscription>()
            .FirstAsync(x => x.TenantId == entity.TenantId);

        if (existing is null)
        {
            await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
            return;
        }

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
    }

    public async Task<TenantSubscription?> FindByTenantIdAsync(Guid tenantId)
    {
        return await _dbContext.SqlSugarClient.Queryable<TenantSubscription>()
            .FirstAsync(x => x.TenantId == tenantId);
    }

    public async Task<IReadOnlyList<TenantSubscription>> GetListAsync(Guid? tenantId = null)
    {
        return await _dbContext.SqlSugarClient.Queryable<TenantSubscription>()
            .WhereIF(tenantId.HasValue, x => x.TenantId == tenantId!.Value)
            .OrderByDescending(x => x.LastModificationTime)
            .ToListAsync();
    }

    private static void Normalize(TenantSubscription entity)
    {
        entity.PlanCode = entity.PlanCode.Trim();
        entity.LastModificationTime = DateTime.UtcNow;
    }
}
