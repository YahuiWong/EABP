using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.BpmManagement.Domain.Models;
using E.ABP.Modules.BpmManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.BpmManagement.SqlSugarCore.Stores;

public class SqlSugarBpmProcessDefinitionStore : IBpmProcessDefinitionStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarBpmProcessDefinitionStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task UpsertAsync(BpmProcessDefinition entity)
    {
        Normalize(entity);
        var existing = await _dbContext.SqlSugarClient.Queryable<BpmProcessDefinition>()
            .FirstAsync(x => x.Key == entity.Key);

        if (existing is null)
        {
            await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
            return;
        }

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
    }

    public async Task<BpmProcessDefinition?> FindAsync(string key)
    {
        return await _dbContext.SqlSugarClient.Queryable<BpmProcessDefinition>()
            .FirstAsync(x => x.Key == key.Trim());
    }

    public async Task<IReadOnlyList<BpmProcessDefinition>> GetListAsync()
    {
        return await _dbContext.SqlSugarClient.Queryable<BpmProcessDefinition>()
            .OrderBy(x => x.Key, OrderByType.Asc)
            .ToListAsync();
    }

    public Task DeleteAsync(string key)
    {
        return _dbContext.SqlSugarClient.Deleteable<BpmProcessDefinition>()
            .Where(x => x.Key == key.Trim())
            .ExecuteCommandAsync();
    }

    private static void Normalize(BpmProcessDefinition entity)
    {
        entity.Key = entity.Key.Trim();
        entity.Name = entity.Name.Trim();
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? string.Empty : entity.Description.Trim();
        entity.LastModificationTime = DateTime.UtcNow;
    }
}
