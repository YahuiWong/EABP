using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.SaasManagement.Domain.Models;
using E.ABP.Modules.SaasManagement.Domain.Repositories;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.SaasManagement.SqlSugarCore.Stores;

public class SqlSugarSaasPlanStore : ISaasPlanStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarSaasPlanStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task UpsertAsync(SaasPlan entity)
    {
        Normalize(entity);
        var existing = await _dbContext.SqlSugarClient.Queryable<SaasPlan>()
            .FirstAsync(x => x.Code == entity.Code);

        if (existing is null)
        {
            await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
            return;
        }

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
    }

    public async Task<SaasPlan?> FindByCodeAsync(string code)
    {
        var normalizedCode = code.Trim();
        return await _dbContext.SqlSugarClient.Queryable<SaasPlan>()
            .FirstAsync(x => x.Code == normalizedCode);
    }

    public async Task<IReadOnlyList<SaasPlan>> GetListAsync()
    {
        return await _dbContext.SqlSugarClient.Queryable<SaasPlan>()
            .OrderBy(x => x.Code)
            .ToListAsync();
    }

    public Task DeleteAsync(string code)
    {
        var normalizedCode = code.Trim();
        return _dbContext.SqlSugarClient.Deleteable<SaasPlan>()
            .Where(x => x.Code == normalizedCode)
            .ExecuteCommandAsync();
    }

    private static void Normalize(SaasPlan entity)
    {
        entity.Code = entity.Code.Trim();
        entity.Name = entity.Name.Trim();
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? string.Empty : entity.Description.Trim();
        entity.Currency = string.IsNullOrWhiteSpace(entity.Currency) ? "CNY" : entity.Currency.Trim().ToUpperInvariant();
        entity.BillingCycle = string.IsNullOrWhiteSpace(entity.BillingCycle) ? "Monthly" : entity.BillingCycle.Trim();
        entity.LastModificationTime = DateTime.UtcNow;
    }
}
