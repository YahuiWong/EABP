using System.Collections.Concurrent;
using E.ABP.Modules.WorkflowManagement.Domain.Models;
using E.ABP.Modules.WorkflowManagement.Domain.Repositories;

namespace E.ABP.Modules.WorkflowManagement.Application.Services;

public class InMemoryWorkflowDefinitionStore : IWorkflowDefinitionStore
{
    private readonly ConcurrentDictionary<string, WorkflowDefinition> _entities = new(StringComparer.OrdinalIgnoreCase);

    public Task UpsertAsync(WorkflowDefinition entity)
    {
        _entities[entity.Key] = entity;
        return Task.CompletedTask;
    }

    public Task<WorkflowDefinition?> FindAsync(string key)
    {
        _entities.TryGetValue(key, out var entity);
        return Task.FromResult(entity);
    }

    public Task<IReadOnlyList<WorkflowDefinition>> GetListAsync()
    {
        var items = _entities.Values.OrderBy(x => x.Key).ToList();
        return Task.FromResult((IReadOnlyList<WorkflowDefinition>)items);
    }

    public Task DeleteAsync(string key)
    {
        _entities.TryRemove(key, out _);
        return Task.CompletedTask;
    }
}
