using System.Collections.Concurrent;
using E.ABP.Modules.SaasManagement.Domain.Models;
using E.ABP.Modules.SaasManagement.Domain.Repositories;

namespace E.ABP.Modules.SaasManagement.Application.Services;

public class InMemorySaasPlanStore : ISaasPlanStore
{
    private readonly ConcurrentDictionary<string, SaasPlan> _entities = new(StringComparer.OrdinalIgnoreCase);

    public Task UpsertAsync(SaasPlan entity)
    {
        _entities[entity.Code] = entity;
        return Task.CompletedTask;
    }

    public Task<SaasPlan?> FindByCodeAsync(string code)
    {
        _entities.TryGetValue(code, out var entity);
        return Task.FromResult(entity);
    }

    public Task<IReadOnlyList<SaasPlan>> GetListAsync()
    {
        var items = _entities.Values.OrderBy(x => x.Code).ToList();
        return Task.FromResult((IReadOnlyList<SaasPlan>)items);
    }

    public Task DeleteAsync(string code)
    {
        _entities.TryRemove(code, out _);
        return Task.CompletedTask;
    }
}
