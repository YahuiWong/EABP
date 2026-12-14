using System.Collections.Concurrent;
using E.ABP.Modules.LanguageManagement.Domain.Models;
using E.ABP.Modules.LanguageManagement.Domain.Repositories;

namespace E.ABP.Modules.LanguageManagement.Application.Services;

public class InMemoryLanguageTextStore : ILanguageTextStore
{
    private readonly ConcurrentDictionary<string, LanguageTextEntry> _entries = new(StringComparer.OrdinalIgnoreCase);

    public Task UpsertAsync(LanguageTextEntry entry)
    {
        _entries[BuildKey(entry.Resource, entry.Culture, entry.Key)] = entry;
        return Task.CompletedTask;
    }

    public Task<LanguageTextEntry?> FindAsync(string resource, string culture, string key)
    {
        _entries.TryGetValue(BuildKey(resource, culture, key), out var entry);
        return Task.FromResult(entry);
    }

    public Task<IReadOnlyList<LanguageTextEntry>> GetListAsync(string resource, string culture)
    {
        var result = _entries.Values
            .Where(x => x.Resource.Equals(resource, StringComparison.OrdinalIgnoreCase) &&
                        x.Culture.Equals(culture, StringComparison.OrdinalIgnoreCase))
            .OrderBy(x => x.Key)
            .ToList();

        return Task.FromResult((IReadOnlyList<LanguageTextEntry>)result);
    }

    public Task DeleteAsync(string resource, string culture, string key)
    {
        _entries.TryRemove(BuildKey(resource, culture, key), out _);
        return Task.CompletedTask;
    }

    private static string BuildKey(string resource, string culture, string key)
    {
        return $"{resource}::{culture}::{key}";
    }
}
