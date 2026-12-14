using E.ABP.Framework.Core;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;
using Volo.Abp.ObjectMapping;

namespace E.ABP.Framework.Mapster;

/// <summary>
/// EABP框架Mapster模块
/// 用于配置和注册Mapster相关服务
/// </summary>
[DependsOn(
    typeof(EABPFrameworkCoreModule),
    typeof(AbpObjectMappingModule)
)]
public class EABPFrameworkMapsterModule:AbpModule
{
    /// <summary>
    /// 配置服务
    /// </summary>
    /// <param name="context">服务配置上下文</param>
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var services = context.Services;

        // 注册Mapster相关服务
        services.AddTransient<IAutoObjectMappingProvider, MapsterAutoObjectMappingProvider>();
        services.AddTransient<IObjectMapper, MapsterObjectMapper>();
    }
}