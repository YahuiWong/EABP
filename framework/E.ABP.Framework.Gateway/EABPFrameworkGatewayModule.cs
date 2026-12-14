using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using E.ABP.Framework.Core;
using E.ABP.Framework.Gateway.Options;
using E.ABP.Framework.Gateway.Transforms;
using Yarp.ReverseProxy.Transforms.Builder;

namespace E.ABP.Framework.Gateway;

[DependsOn(typeof(EABPFrameworkCoreModule))]
public class EABPFrameworkGatewayModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        Configure<EabpGatewayOptions>(configuration.GetSection("Gateway"));

        context.Services
            .AddReverseProxy()
            .LoadFromConfig(configuration.GetSection("ReverseProxy"));

        context.Services.TryAddEnumerable(
            ServiceDescriptor.Singleton<ITransformProvider, GatewayHeaderTransformProvider>());
    }
}
