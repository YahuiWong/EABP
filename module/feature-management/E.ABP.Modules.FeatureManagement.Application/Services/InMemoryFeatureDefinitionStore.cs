using System.Collections.Concurrent;
using E.ABP.Modules.FeatureManagement.Domain.Models;
using E.ABP.Modules.FeatureManagement.Domain.Repositories;

namespace E.ABP.Modules.FeatureManagement.Application.Services;

public class InMemoryFeatureDefinitionStore : IFeatureDefinitionStore
{
    private readonly ConcurrentDictionary<Guid, FeatureDefinition> _entities = new();

    public Task<IReadOnlyList<FeatureDefinition>> GetListAsync(string? key, string? name, int skipCount, int maxResultCount)
    {
        var query = BuildQuery(key, name);
        var safeSkipCount = Math.Max(skipCount, 0);
        var safeMaxResultCount = maxResultCount <= 0 ? 10 : maxResultCount;
        return Task.FromResult((IReadOnlyList<FeatureDefinition>)query
            .Skip(safeSkipCount)
            .Take(safeMaxResultCount)
            .ToList());
    }

    public Task<int> GetCountAsync(string? key, string? name)
    {
        return Task.FromResult(BuildQuery(key, name).Count());
    }

    public Task<IReadOnlyList<FeatureDefinition>> GetAllAsync()
    {
        return Task.FromResult((IReadOnlyList<FeatureDefinition>)BuildQuery(null, null).ToList());
    }

    public Task<FeatureDefinition?> FindByIdAsync(Guid id)
    {
        _entities.TryGetValue(id, out var entity);
        return Task.FromResult(entity);
    }

    public Task<FeatureDefinition?> FindByKeyAsync(string key)
    {
        var entity = _entities.Values.FirstOrDefault(x => x.Key.Equals(key, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(entity);
    }

    public Task<FeatureDefinition> InsertAsync(FeatureDefinition entity)
    {
        _entities[entity.Id] = entity;
        return Task.FromResult(entity);
    }

    public Task<FeatureDefinition> UpdateAsync(FeatureDefinition entity)
    {
        _entities[entity.Id] = entity;
        return Task.FromResult(entity);
    }

    public Task DeleteAsync(Guid id)
    {
        _entities.TryRemove(id, out _);
        return Task.CompletedTask;
    }

    private IEnumerable<FeatureDefinition> BuildQuery(string? key, string? name)
    {
        var query = _entities.Values.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(key))
        {
            query = query.Where(x => x.Key.Contains(key.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        if (!string.IsNullOrWhiteSpace(name))
        {
            query = query.Where(x => x.Name.Contains(name.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        return query.OrderBy(x => x.Key);
    }
}
