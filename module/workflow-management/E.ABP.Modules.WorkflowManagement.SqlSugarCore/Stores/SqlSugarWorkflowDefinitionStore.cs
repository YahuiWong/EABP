using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.WorkflowManagement.Domain.Models;
using E.ABP.Modules.WorkflowManagement.Domain.Repositories;
using SqlSugar;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.WorkflowManagement.SqlSugarCore.Stores;

public class SqlSugarWorkflowDefinitionStore : IWorkflowDefinitionStore, ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public SqlSugarWorkflowDefinitionStore(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task UpsertAsync(WorkflowDefinition entity)
    {
        Normalize(entity);
        var existing = await _dbContext.SqlSugarClient.Queryable<WorkflowDefinition>()
            .FirstAsync(x => x.Key == entity.Key);

        if (existing is null)
        {
            await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
            return;
        }

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
    }

    public async Task<WorkflowDefinition?> FindAsync(string key)
    {
        return await _dbContext.SqlSugarClient.Queryable<WorkflowDefinition>()
            .FirstAsync(x => x.Key == key.Trim());
    }

    public async Task<IReadOnlyList<WorkflowDefinition>> GetListAsync()
    {
        return await _dbContext.SqlSugarClient.Queryable<WorkflowDefinition>()
            .OrderBy(x => x.Key, OrderByType.Asc)
            .ToListAsync();
    }

    public Task DeleteAsync(string key)
    {
        return _dbContext.SqlSugarClient.Deleteable<WorkflowDefinition>()
            .Where(x => x.Key == key.Trim())
            .ExecuteCommandAsync();
    }

    private static void Normalize(WorkflowDefinition entity)
    {
        entity.Key = entity.Key.Trim();
        entity.Name = entity.Name.Trim();
        entity.Description = string.IsNullOrWhiteSpace(entity.Description) ? string.Empty : entity.Description.Trim();
        entity.LastModificationTime = DateTime.UtcNow;
    }
}
