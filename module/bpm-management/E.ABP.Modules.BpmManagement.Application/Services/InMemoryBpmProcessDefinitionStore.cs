using System.Collections.Concurrent;
using E.ABP.Modules.BpmManagement.Domain.Models;
using E.ABP.Modules.BpmManagement.Domain.Repositories;

namespace E.ABP.Modules.BpmManagement.Application.Services;

public class InMemoryBpmProcessDefinitionStore : IBpmProcessDefinitionStore
{
    private readonly ConcurrentDictionary<string, BpmProcessDefinition> _entities = new(StringComparer.OrdinalIgnoreCase);

    public Task UpsertAsync(BpmProcessDefinition entity)
    {
        _entities[entity.Key] = entity;
        return Task.CompletedTask;
    }

    public Task<BpmProcessDefinition?> FindAsync(string key)
    {
        _entities.TryGetValue(key, out var entity);
        return Task.FromResult(entity);
    }

    public Task<IReadOnlyList<BpmProcessDefinition>> GetListAsync()
    {
        var items = _entities.Values.OrderBy(x => x.Key).ToList();
        return Task.FromResult((IReadOnlyList<BpmProcessDefinition>)items);
    }

    public Task DeleteAsync(string key)
    {
        _entities.TryRemove(key, out _);
        return Task.CompletedTask;
    }
}
