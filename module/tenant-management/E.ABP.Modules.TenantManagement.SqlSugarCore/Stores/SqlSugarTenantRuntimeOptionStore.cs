using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.TenantManagement.Domain.Models;
using E.ABP.Modules.TenantManagement.Domain.Repositories;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.TenantManagement.SqlSugarCore.Stores;

public class SqlSugarTenantRuntimeOptionStore : ITenantRuntimeOptionStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarTenantRuntimeOptionStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<TenantRuntimeOption>> GetListAsync(
        Guid tenantId,
        string? optionGroup = null,
        bool? isEnabled = null)
    {
        return await _dbContext.SqlSugarClient.Queryable<TenantRuntimeOption>()
            .Where(x => x.TenantId == tenantId)
            .WhereIF(!string.IsNullOrWhiteSpace(optionGroup), x => x.OptionGroup == optionGroup!.Trim())
            .WhereIF(isEnabled.HasValue, x => x.IsEnabled == isEnabled!.Value)
            .OrderBy(x => x.OptionGroup)
            .OrderBy(x => x.OptionKey)
            .ToListAsync();
    }

    public async Task<TenantRuntimeOption?> FindByIdAsync(Guid id)
    {
        return await _dbContext.SqlSugarClient.Queryable<TenantRuntimeOption>()
            .FirstAsync(x => x.Id == id);
    }

    public async Task<TenantRuntimeOption?> FindByTenantAndKeyAsync(Guid tenantId, string optionGroup, string optionKey)
    {
        var normalizedGroup = optionGroup.Trim();
        var normalizedKey = optionKey.Trim();
        return await _dbContext.SqlSugarClient.Queryable<TenantRuntimeOption>()
            .FirstAsync(x => x.TenantId == tenantId && x.OptionGroup == normalizedGroup && x.OptionKey == normalizedKey);
    }

    public async Task<TenantRuntimeOption> InsertAsync(TenantRuntimeOption entity)
    {
        Normalize(entity);
        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return entity;
    }

    public async Task<TenantRuntimeOption> UpdateAsync(TenantRuntimeOption entity)
    {
        Normalize(entity);
        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return entity;
    }

    public Task DeleteAsync(Guid id)
    {
        return _dbContext.SqlSugarClient.Deleteable<TenantRuntimeOption>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync();
    }

    private static void Normalize(TenantRuntimeOption entity)
    {
        entity.OptionGroup = string.IsNullOrWhiteSpace(entity.OptionGroup) ? "General" : entity.OptionGroup.Trim();
        entity.OptionKey = entity.OptionKey.Trim();
        entity.OptionValue = entity.OptionValue.Trim();
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? null : entity.Description.Trim();
    }
}
