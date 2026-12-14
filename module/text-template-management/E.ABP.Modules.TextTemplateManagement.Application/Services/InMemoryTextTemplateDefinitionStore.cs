using System.Collections.Concurrent;
using E.ABP.Modules.TextTemplateManagement.Domain.Models;
using E.ABP.Modules.TextTemplateManagement.Domain.Repositories;

namespace E.ABP.Modules.TextTemplateManagement.Application.Services;

public class InMemoryTextTemplateDefinitionStore : ITextTemplateDefinitionStore
{
    private readonly ConcurrentDictionary<Guid, TextTemplateDefinition> _entities = new();

    public Task<IReadOnlyList<TextTemplateDefinition>> GetListAsync(string? keyword)
    {
        var query = _entities.Values.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var keywordValue = keyword.Trim();
            query = query.Where(x => x.Name.Contains(keywordValue, StringComparison.OrdinalIgnoreCase)
                                     || x.DisplayName.Contains(keywordValue, StringComparison.OrdinalIgnoreCase));
        }

        var items = query.OrderBy(x => x.Name).ToList();
        return Task.FromResult((IReadOnlyList<TextTemplateDefinition>)items);
    }

    public Task<TextTemplateDefinition?> FindByIdAsync(Guid id)
    {
        _entities.TryGetValue(id, out var entity);
        return Task.FromResult(entity);
    }

    public Task<TextTemplateDefinition?> FindByNameAsync(string name)
    {
        var entity = _entities.Values.FirstOrDefault(x => x.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(entity);
    }

    public Task UpsertAsync(TextTemplateDefinition entity)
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
