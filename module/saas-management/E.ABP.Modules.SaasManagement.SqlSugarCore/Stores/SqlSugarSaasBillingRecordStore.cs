using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.SaasManagement.Domain.Models;
using E.ABP.Modules.SaasManagement.Domain.Repositories;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.SaasManagement.SqlSugarCore.Stores;

public class SqlSugarSaasBillingRecordStore : ISaasBillingRecordStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarSaasBillingRecordStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(SaasBillingRecord entity)
    {
        entity.PlanCode = entity.PlanCode.Trim();
        entity.Action = entity.Action.Trim();
        entity.BillingPeriod = entity.BillingPeriod.Trim();
        entity.CreationTime = entity.CreationTime == default ? DateTime.UtcNow : entity.CreationTime;
        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
    }

    public async Task<IReadOnlyList<SaasBillingRecord>> GetListAsync(Guid? tenantId = null)
    {
        return await _dbContext.SqlSugarClient.Queryable<SaasBillingRecord>()
            .WhereIF(tenantId.HasValue, x => x.TenantId == tenantId!.Value)
            .OrderByDescending(x => x.CreationTime)
            .ToListAsync();
    }
}
