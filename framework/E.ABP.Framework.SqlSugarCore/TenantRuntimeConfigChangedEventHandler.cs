using Volo.Abp.DependencyInjection;
using Volo.Abp.EventBus;
using Volo.Abp.EventBus.Distributed;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.SqlSugarCore;

public class TenantRuntimeConfigChangedEventHandler :
    IDistributedEventHandler<TenantRuntimeConfigChangedEto>,
    ILocalEventHandler<TenantRuntimeConfigChangedEto>,
    ITransientDependency
{
    private readonly ITenantRuntimeConfigProvider _tenantRuntimeConfigProvider;

    public TenantRuntimeConfigChangedEventHandler(ITenantRuntimeConfigProvider tenantRuntimeConfigProvider)
    {
        _tenantRuntimeConfigProvider = tenantRuntimeConfigProvider;
    }

    public async Task HandleEventAsync(TenantRuntimeConfigChangedEto eventData)
    {
        await _tenantRuntimeConfigProvider.InvalidateAsync(eventData.TenantId, eventData.TenantName);
    }
}
