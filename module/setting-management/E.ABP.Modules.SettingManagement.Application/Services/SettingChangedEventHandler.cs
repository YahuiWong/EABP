using E.ABP.Modules.SettingManagement.Domain.Shared.Events;
using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;
using Volo.Abp.EventBus.Distributed;

namespace E.ABP.Modules.SettingManagement.Application.Services;

public class SettingChangedEventHandler :
    ILocalEventHandler<SettingChangedEto>,
    IDistributedEventHandler<SettingChangedEto>,
    ITransientDependency
{
    private readonly ISettingCacheVersionProvider _cacheVersionProvider;

    public SettingChangedEventHandler(ISettingCacheVersionProvider cacheVersionProvider)
    {
        _cacheVersionProvider = cacheVersionProvider;
    }

    public async Task HandleEventAsync(SettingChangedEto eventData)
    {
        if (!string.IsNullOrWhiteSpace(eventData.Version))
        {
            await _cacheVersionProvider.SetVersionAsync(eventData.Version);
        }
    }
}
