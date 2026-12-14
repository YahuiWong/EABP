using System.Collections.Concurrent;
using E.ABP.Modules.TextTemplateManagement.Domain.Models;
using E.ABP.Modules.TextTemplateManagement.Domain.Repositories;

namespace E.ABP.Modules.TextTemplateManagement.Application.Services;

public class InMemoryTextTemplateContentStore : ITextTemplateContentStore
{
    private readonly ConcurrentDictionary<Guid, TextTemplateContent> _entities = new();

    public Task<IReadOnlyList<TextTemplateContent>> GetListAsync(string? templateName)
    {
        var query = _entities.Values.AsEnumerable();
        if (!string.IsNullOrWhiteSpace(templateName))
        {
            query = query.Where(x => x.TemplateName.Equals(templateName.Trim(), StringComparison.OrdinalIgnoreCase));
        }

        var items = query.OrderBy(x => x.TemplateName).ThenBy(x => x.CultureName).ToList();
        return Task.FromResult((IReadOnlyList<TextTemplateContent>)items);
    }

    public Task<TextTemplateContent?> FindByIdAsync(Guid id)
    {
        _entities.TryGetValue(id, out var entity);
        return Task.FromResult(entity);
    }

    public Task<TextTemplateContent?> FindByTemplateAndCultureAsync(string templateName, string cultureName)
    {
        var entity = _entities.Values.FirstOrDefault(x =>
            x.TemplateName.Equals(templateName, StringComparison.OrdinalIgnoreCase)
            && x.CultureName.Equals(cultureName, StringComparison.OrdinalIgnoreCase));
        return Task.FromResult(entity);
    }

    public Task UpsertAsync(TextTemplateContent entity)
    {
        _entities[entity.Id] = entity;
        return Task.CompletedTask;
    }

    public Task DeleteAsync(Guid id)
    {
        _entities.TryRemove(id, out _);
        return Task.CompletedTask;
    }

    public Task DeleteByTemplateAsync(string templateName)
    {
        var ids = _entities.Values
            .Where(x => x.TemplateName.Equals(templateName, StringComparison.OrdinalIgnoreCase))
            .Select(x => x.Id)
            .ToList();

        foreach (var id in ids)
        {
            _entities.TryRemove(id, out _);
        }

        return Task.CompletedTask;
    }
}
