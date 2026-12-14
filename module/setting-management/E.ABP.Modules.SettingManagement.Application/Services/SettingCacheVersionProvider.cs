using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.SettingManagement.Application.Services;

public class SettingCacheVersionProvider : ISettingCacheVersionProvider, ITransientDependency
{
    private const string VersionCacheKey = "SettingManagement:CacheVersion";

    private readonly IDistributedCache _distributedCache;
    private readonly ILogger<SettingCacheVersionProvider> _logger;

    public SettingCacheVersionProvider(
        IDistributedCache distributedCache,
        ILogger<SettingCacheVersionProvider> logger)
    {
        _distributedCache = distributedCache;
        _logger = logger;
    }

    public async Task<string> GetVersionAsync(CancellationToken cancellationToken = default)
    {
        var version = await _distributedCache.GetStringAsync(VersionCacheKey, cancellationToken);
        if (!string.IsNullOrWhiteSpace(version))
        {
            return version;
        }

        var initialized = Guid.NewGuid().ToString("N");
        await SetVersionAsync(initialized, cancellationToken);
        return initialized;
    }

    public async Task<string> BumpAsync(CancellationToken cancellationToken = default)
    {
        var version = Guid.NewGuid().ToString("N");
        await SetVersionAsync(version, cancellationToken);
        return version;
    }

    public async Task SetVersionAsync(string version, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            return;
        }

        try
        {
            await _distributedCache.SetStringAsync(
                VersionCacheKey,
                version,
                new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromDays(30)
                },
                cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to set setting cache version. version={Version}", version);
        }
    }
}
