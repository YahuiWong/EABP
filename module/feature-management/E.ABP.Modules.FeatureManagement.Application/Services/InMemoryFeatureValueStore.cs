using System.Collections.Concurrent;
using E.ABP.Modules.FeatureManagement.Domain.Repositories;

namespace E.ABP.Modules.FeatureManagement.Application.Services;

public class InMemoryFeatureValueStore : IFeatureValueStore
{
    private readonly ConcurrentDictionary<string, string> _values = new();

    public Task<string?> GetAsync(string featureKey, Guid? tenantId)
    {
        _values.TryGetValue(BuildKey(featureKey, NormalizeTenantId(tenantId)), out var value);
        return Task.FromResult(value);
    }

    public Task<IDictionary<string, string>> GetAllAsync(Guid? tenantId)
    {
        var prefix = BuildTenantPrefix(NormalizeTenantId(tenantId));
        var result = _values
            .Where(x => x.Key.StartsWith(prefix, StringComparison.Ordinal))
            .ToDictionary(
                x => x.Key[prefix.Length..],
                x => x.Value,
                StringComparer.OrdinalIgnoreCase);
        return Task.FromResult<IDictionary<string, string>>(result);
    }

    public Task SetAsync(string featureKey, string value, Guid? tenantId)
    {
        _values[BuildKey(featureKey, NormalizeTenantId(tenantId))] = value;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string featureKey, Guid? tenantId)
    {
        _values.TryRemove(BuildKey(featureKey, NormalizeTenantId(tenantId)), out _);
        return Task.CompletedTask;
    }

    public Task RemoveAllAsync(string featureKey)
    {
        var keys = _values.Keys
            .Where(x => x.EndsWith(featureKey, StringComparison.OrdinalIgnoreCase))
            .ToList();
        foreach (var key in keys)
        {
            _values.TryRemove(key, out _);
        }

        return Task.CompletedTask;
    }

    private static string BuildKey(string featureKey, Guid? tenantId)
    {
        return $"{BuildTenantPrefix(tenantId)}{featureKey}";
    }

    private static string BuildTenantPrefix(Guid? tenantId)
    {
        return tenantId.HasValue ? $"tenant:{tenantId.Value:N}:" : "host:";
    }

    private static Guid? NormalizeTenantId(Guid? tenantId)
    {
        return tenantId == Guid.Empty ? null : tenantId;
    }
}
