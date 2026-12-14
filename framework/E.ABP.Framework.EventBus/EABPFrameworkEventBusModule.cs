using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using E.ABP.Framework.Core;
using E.ABP.Framework.EventBus.Options;

namespace E.ABP.Framework.EventBus;

[DependsOn(typeof(EABPFrameworkCoreModule))]
public class EABPFrameworkEventBusModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        Configure<EabpEventBusOptions>(configuration.GetSection("EventBus"));
        context.Services.TryAddTransient<IEabpEventPublisher, EabpEventPublisher>();
    }
}
