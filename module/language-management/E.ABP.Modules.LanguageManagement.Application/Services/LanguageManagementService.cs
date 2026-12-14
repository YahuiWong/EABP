using E.ABP.Modules.LanguageManagement.Application.Contracts.Dtos;
using E.ABP.Modules.LanguageManagement.Application.Contracts.IServices;
using E.ABP.Modules.LanguageManagement.Domain.Models;
using E.ABP.Modules.LanguageManagement.Domain.Repositories;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.LanguageManagement.Application.Services;

public class LanguageManagementService : ApplicationService, ILanguageManagementService
{
    private readonly ILanguageTextStore _store;
    private readonly LanguageRuntimeCache _cache;

    public LanguageManagementService(ILanguageTextStore store, LanguageRuntimeCache cache)
    {
        _store = store;
        _cache = cache;
    }

    public async Task<LanguageTextDto> UpsertAsync(UpsertLanguageTextInput input)
    {
        if (string.IsNullOrWhiteSpace(input.Key))
        {
            throw new UserFriendlyException("Language key cannot be empty.");
        }

        var normalizedResource = NormalizeResource(input.Resource);
        var normalizedCulture = NormalizeCulture(input.Culture);

        var existing = await _store.FindAsync(normalizedResource, normalizedCulture, input.Key);
        var entry = existing ?? new LanguageTextEntry
        {
            Id = Guid.NewGuid(),
            Resource = normalizedResource,
            Culture = normalizedCulture,
            Key = input.Key
        };

        entry.Value = input.Value;
        entry.LastModificationTime = DateTime.UtcNow;

        await _store.UpsertAsync(entry);
        _cache.Set(normalizedResource, normalizedCulture, entry.Key, entry.Value);

        return MapToDto(entry);
    }

    public async Task<string> GetValueAsync(string resource, string culture, string key)
    {
        var normalizedResource = NormalizeResource(resource);
        var normalizedCulture = NormalizeCulture(culture);

        foreach (var candidate in BuildFallbackChain(normalizedCulture))
        {
            if (_cache.TryGet(normalizedResource, candidate, key, out var cached))
            {
                return cached;
            }

            var entry = await _store.FindAsync(normalizedResource, candidate, key);
            if (entry is not null)
            {
                _cache.Set(normalizedResource, candidate, key, entry.Value);
                return entry.Value;
            }
        }

        return key;
    }

    public async Task<IReadOnlyList<LanguageTextDto>> GetListAsync(string resource, string culture)
    {
        var entries = await _store.GetListAsync(NormalizeResource(resource), NormalizeCulture(culture));
        return entries.Select(MapToDto).ToList();
    }

    public async Task DeleteAsync(string resource, string culture, string key)
    {
        var normalizedResource = NormalizeResource(resource);
        var normalizedCulture = NormalizeCulture(culture);

        await _store.DeleteAsync(normalizedResource, normalizedCulture, key);
        _cache.Remove(normalizedResource, normalizedCulture, key);
    }

    private static IReadOnlyList<string> BuildFallbackChain(string culture)
    {
        var chain = new List<string>();

        if (!string.IsNullOrWhiteSpace(culture))
        {
            chain.Add(culture);

            var dashIndex = culture.IndexOf('-', StringComparison.Ordinal);
            if (dashIndex > 0)
            {
                var parent = culture[..dashIndex];
                if (!chain.Contains(parent, StringComparer.OrdinalIgnoreCase))
                {
                    chain.Add(parent);
                }
            }
        }

        if (!chain.Contains("en", StringComparer.OrdinalIgnoreCase))
        {
            chain.Add("en");
        }

        return chain;
    }

    private static string NormalizeResource(string resource)
    {
        return string.IsNullOrWhiteSpace(resource) ? "Default" : resource.Trim();
    }

    private static string NormalizeCulture(string culture)
    {
        return string.IsNullOrWhiteSpace(culture) ? "en" : culture.Trim();
    }

    private static LanguageTextDto MapToDto(LanguageTextEntry entry)
    {
        return new LanguageTextDto
        {
            Id = entry.Id,
            Resource = entry.Resource,
            Culture = entry.Culture,
            Key = entry.Key,
            Value = entry.Value,
            LastModificationTime = entry.LastModificationTime
        };
    }
}
