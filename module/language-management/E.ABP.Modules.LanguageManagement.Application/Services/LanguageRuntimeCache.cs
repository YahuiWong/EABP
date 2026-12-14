using System.Collections.Concurrent;

namespace E.ABP.Modules.LanguageManagement.Application.Services;

public class LanguageRuntimeCache
{
    private readonly ConcurrentDictionary<string, string> _cache = new(StringComparer.OrdinalIgnoreCase);

    public bool TryGet(string resource, string culture, string key, out string value)
    {
        return _cache.TryGetValue(BuildKey(resource, culture, key), out value!);
    }

    public void Set(string resource, string culture, string key, string value)
    {
        _cache[BuildKey(resource, culture, key)] = value;
    }

    public void Remove(string resource, string culture, string key)
    {
        _cache.TryRemove(BuildKey(resource, culture, key), out _);
    }

    private static string BuildKey(string resource, string culture, string key)
    {
        return $"{resource}::{culture}::{key}";
    }
}
