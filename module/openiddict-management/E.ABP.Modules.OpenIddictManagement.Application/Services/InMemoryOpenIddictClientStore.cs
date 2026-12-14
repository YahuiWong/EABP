using System.Collections.Concurrent;
using E.ABP.Modules.OpenIddictManagement.Domain.Models;
using E.ABP.Modules.OpenIddictManagement.Domain.Repositories;

namespace E.ABP.Modules.OpenIddictManagement.Application.Services;

public class InMemoryOpenIddictClientStore : IOpenIddictClientStore
{
    private readonly ConcurrentDictionary<Guid, OpenIddictClient> _entities = new();

    public Task<IReadOnlyList<OpenIddictClient>> GetListAsync(string? keyword, bool? isActive)
    {
        var query = _entities.Values.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var keywordValue = keyword.Trim();
            query = query.Where(x => x.ClientId.Contains(keywordValue, StringComparison.OrdinalIgnoreCase)
                                     || x.ClientName.Contains(keywordValue, StringComparison.OrdinalIgnoreCase));
        }

        if (isActive.HasValue)
        {
            query = query.Where(x => x.IsActive == isActive.Value);
        }

        var items = query.OrderBy(x => x.ClientId).ToList();
        return Task.FromResult((IReadOnlyList<OpenIddictClient>)items);
    }

    public Task<OpenIddictClient?> FindByIdAsync(Guid id)
    {
        _entities.TryGetValue(id, out var entity);
        return Task.FromResult(entity);
    }

    public Task<OpenIddictClient?> FindByClientIdAsync(string clientId)
    {
        var entity = _entities.Values.FirstOrDefault(x => x.ClientId.Equals(clientId, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(entity);
    }

    public Task UpsertAsync(OpenIddictClient entity)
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
