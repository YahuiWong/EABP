using System.Collections.Concurrent;
using E.ABP.Modules.ReportManagement.Domain.Models;
using E.ABP.Modules.ReportManagement.Domain.Repositories;

namespace E.ABP.Modules.ReportManagement.Application.Services;

public class InMemoryReportDefinitionStore : IReportDefinitionStore
{
    private readonly ConcurrentDictionary<string, ReportDefinition> _entities = new(StringComparer.OrdinalIgnoreCase);

    public Task UpsertAsync(ReportDefinition entity)
    {
        _entities[entity.Key] = entity;
        return Task.CompletedTask;
    }

    public Task<ReportDefinition?> FindAsync(string key)
    {
        _entities.TryGetValue(key, out var entity);
        return Task.FromResult(entity);
    }

    public Task<IReadOnlyList<ReportDefinition>> GetListAsync()
    {
        var items = _entities.Values.OrderBy(x => x.Key).ToList();
        return Task.FromResult((IReadOnlyList<ReportDefinition>)items);
    }

    public Task DeleteAsync(string key)
    {
        _entities.TryRemove(key, out _);
        return Task.CompletedTask;
    }
}
