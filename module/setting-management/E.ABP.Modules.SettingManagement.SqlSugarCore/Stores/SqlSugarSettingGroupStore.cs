using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.SettingManagement.Domain.Models;
using E.ABP.Modules.SettingManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.SettingManagement.SqlSugarCore.Stores;

public class SqlSugarSettingGroupStore : ISettingGroupStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarSettingGroupStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<SettingGroup>> GetListAsync()
    {
        var items = await _dbContext.SqlSugarClient.Queryable<SettingGroup>()
            .OrderBy(x => x.Sort, OrderByType.Asc)
            .OrderBy(x => x.GroupKey, OrderByType.Asc)
            .ToListAsync();
        return items;
    }

    public async Task<SettingGroup?> FindByIdAsync(Guid id)
    {
        return await _dbContext.SqlSugarClient.Queryable<SettingGroup>()
            .FirstAsync(x => x.Id == id);
    }

    public async Task<SettingGroup?> FindByKeyAsync(string groupKey)
    {
        var normalizedGroupKey = NormalizeGroupKey(groupKey);
        return await _dbContext.SqlSugarClient.Queryable<SettingGroup>()
            .FirstAsync(x => x.GroupKey == normalizedGroupKey);
    }

    public async Task<SettingGroup> InsertAsync(SettingGroup entity)
    {
        NormalizeEntity(entity);
        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return entity;
    }

    public async Task<SettingGroup> UpdateAsync(SettingGroup entity)
    {
        NormalizeEntity(entity);
        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return entity;
    }

    public Task DeleteAsync(Guid id)
    {
        return _dbContext.SqlSugarClient.Deleteable<SettingGroup>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync();
    }

    private static string NormalizeGroupKey(string groupKey)
    {
        return groupKey.Trim();
    }

    private static void NormalizeEntity(SettingGroup entity)
    {
        entity.GroupName = entity.GroupName.Trim();
        entity.GroupKey = NormalizeGroupKey(entity.GroupKey);
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? null : entity.Description.Trim();
        if (entity.Sort < 0)
        {
            entity.Sort = 0;
        }
    }
}
