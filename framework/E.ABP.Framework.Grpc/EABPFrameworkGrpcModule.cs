using E.ABP.Framework.Core;
using E.ABP.Framework.Grpc.Context;
using E.ABP.Framework.Grpc.Interceptors;
using E.ABP.Framework.Grpc.Options;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Framework.Grpc;

[DependsOn(typeof(EABPFrameworkCoreModule))]
public class EABPFrameworkGrpcModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<GrpcCommunicationOptions>(_ => { });

        context.Services.AddHttpContextAccessor();
        context.Services.TryAddSingleton<IGrpcRequestContextAccessor, AsyncLocalGrpcRequestContextAccessor>();
        context.Services.TryAddTransient<EabpGrpcClientContextInterceptor>();
        context.Services.TryAddTransient<EabpGrpcServerContextInterceptor>();
    }
}
