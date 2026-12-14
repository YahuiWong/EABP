namespace E.ABP.Modules.SettingManagement.Application.Services;

public interface ISettingCacheVersionProvider
{
    Task<string> GetVersionAsync(CancellationToken cancellationToken = default);

    Task<string> BumpAsync(CancellationToken cancellationToken = default);

    Task SetVersionAsync(string version, CancellationToken cancellationToken = default);
}
