using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.PaymentManagement.Domain.Models;
using E.ABP.Modules.PaymentManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.PaymentManagement.SqlSugarCore.Stores;

public class SqlSugarPaymentPlanStore : IPaymentPlanStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarPaymentPlanStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<PaymentPlan>> GetListAsync(bool? isEnabled)
    {
        var items = await _dbContext.SqlSugarClient.Queryable<PaymentPlan>()
            .WhereIF(isEnabled.HasValue, x => x.IsEnabled == isEnabled!.Value)
            .OrderBy(x => x.Code, OrderByType.Asc)
            .ToListAsync();

        return items;
    }

    public async Task<PaymentPlan?> FindByIdAsync(Guid id)
    {
        var entity = await _dbContext.SqlSugarClient.Queryable<PaymentPlan>()
            .FirstAsync(x => x.Id == id);
        return entity;
    }

    public async Task<PaymentPlan?> FindByCodeAsync(string code)
    {
        var normalizedCode = code.Trim();
        var entity = await _dbContext.SqlSugarClient.Queryable<PaymentPlan>()
            .FirstAsync(x => x.Code == normalizedCode);
        return entity;
    }

    public Task UpsertAsync(PaymentPlan entity)
    {
        entity.Code = entity.Code.Trim();
        entity.Name = entity.Name.Trim();
        entity.Currency = string.IsNullOrWhiteSpace(entity.Currency) ? "CNY" : entity.Currency.Trim().ToUpperInvariant();
        entity.BillingCycle = string.IsNullOrWhiteSpace(entity.BillingCycle) ? "Monthly" : entity.BillingCycle.Trim();
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? null : entity.Description.Trim();

        return _dbContext.SqlSugarClient.Storageable(entity)
            .WhereColumns(x => x.Id)
            .ExecuteCommandAsync();
    }

    public Task DeleteAsync(Guid id)
    {
        return _dbContext.SqlSugarClient.Deleteable<PaymentPlan>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync();
    }
}
