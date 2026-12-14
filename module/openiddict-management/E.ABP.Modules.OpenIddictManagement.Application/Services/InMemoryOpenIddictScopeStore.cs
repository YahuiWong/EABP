using System.Collections.Concurrent;
using E.ABP.Modules.OpenIddictManagement.Domain.Models;
using E.ABP.Modules.OpenIddictManagement.Domain.Repositories;

namespace E.ABP.Modules.OpenIddictManagement.Application.Services;

public class InMemoryOpenIddictScopeStore : IOpenIddictScopeStore
{
    private readonly ConcurrentDictionary<Guid, OpenIddictScope> _entities = new();

    public Task<IReadOnlyList<OpenIddictScope>> GetListAsync(string? keyword, bool? isEnabled)
    {
        var query = _entities.Values.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var keywordValue = keyword.Trim();
            query = query.Where(x => x.Name.Contains(keywordValue, StringComparison.OrdinalIgnoreCase)
                                     || x.DisplayName.Contains(keywordValue, StringComparison.OrdinalIgnoreCase));
        }

        if (isEnabled.HasValue)
        {
            query = query.Where(x => x.IsEnabled == isEnabled.Value);
        }

        var items = query.OrderBy(x => x.Name).ToList();
        return Task.FromResult((IReadOnlyList<OpenIddictScope>)items);
    }

    public Task<OpenIddictScope?> FindByIdAsync(Guid id)
    {
        _entities.TryGetValue(id, out var entity);
        return Task.FromResult(entity);
    }

    public Task<OpenIddictScope?> FindByNameAsync(string name)
    {
        var entity = _entities.Values.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(entity);
    }

    public Task UpsertAsync(OpenIddictScope entity)
    {
        _entities[entity.Id] = entity;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id)
    {
        _entities.TryRemove(id, out _);
        return Task.CompletedTask;
    }
}
