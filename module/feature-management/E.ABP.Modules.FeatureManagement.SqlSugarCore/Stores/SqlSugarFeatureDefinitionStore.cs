using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.FeatureManagement.Domain.Models;
using E.ABP.Modules.FeatureManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.FeatureManagement.SqlSugarCore.Stores;

public class SqlSugarFeatureDefinitionStore : IFeatureDefinitionStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarFeatureDefinitionStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<FeatureDefinition>> GetListAsync(string? key, string? name, int skipCount, int maxResultCount)
    {
        var safeSkipCount = Math.Max(skipCount, 0);
        var safeMaxResultCount = maxResultCount <= 0 ? 10 : maxResultCount;

        var items = await BuildQuery(key, name)
            .OrderBy(x => x.Key, OrderByType.Asc)
            .Skip(safeSkipCount)
            .Take(safeMaxResultCount)
            .ToListAsync();

        return items;
    }

    public Task<int> GetCountAsync(string? key, string? name)
    {
        return BuildQuery(key, name).CountAsync();
    }

    public async Task<IReadOnlyList<FeatureDefinition>> GetAllAsync()
    {
        var items = await _dbContext.SqlSugarClient.Queryable<FeatureDefinition>()
            .OrderBy(x => x.Key, OrderByType.Asc)
            .ToListAsync();
        return items;
    }

    public async Task<FeatureDefinition?> FindByIdAsync(Guid id)
    {
        return await _dbContext.SqlSugarClient.Queryable<FeatureDefinition>()
            .FirstAsync(x => x.Id == id);
    }

    public async Task<FeatureDefinition?> FindByKeyAsync(string key)
    {
        var normalizedKey = NormalizeKey(key);
        return await _dbContext.SqlSugarClient.Queryable<FeatureDefinition>()
            .FirstAsync(x => x.Key == normalizedKey);
    }

    public async Task<FeatureDefinition> InsertAsync(FeatureDefinition entity)
    {
        NormalizeEntity(entity);
        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return entity;
    }

    public async Task<FeatureDefinition> UpdateAsync(FeatureDefinition entity)
    {
        NormalizeEntity(entity);
        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return entity;
    }

    public Task DeleteAsync(Guid id)
    {
        return _dbContext.SqlSugarClient.Deleteable<FeatureDefinition>()
            .Where(x => x.Id == id)
            .ExecuteCommandAsync();
    }

    private ISugarQueryable<FeatureDefinition> BuildQuery(string? key, string? name)
    {
        return _dbContext.SqlSugarClient.Queryable<FeatureDefinition>()
            .WhereIF(!string.IsNullOrWhiteSpace(key), x => x.Key.Contains(key!.Trim()))
            .WhereIF(!string.IsNullOrWhiteSpace(name), x => x.Name.Contains(name!.Trim()));
    }

    private static string NormalizeKey(string key)
    {
        return key.Trim();
    }

    private static void NormalizeEntity(FeatureDefinition entity)
    {
        entity.Key = NormalizeKey(entity.Key);
        entity.Name = entity.Name.Trim();
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? null : entity.Description.Trim();
        entity.DefaultValue = entity.DefaultValue.Trim();
    }
}
