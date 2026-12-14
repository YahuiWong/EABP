using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Volo.Abp;
using Volo.Abp.AspNetCore.WebClientInfo;
using Volo.Abp.Modularity;
using E.ABP.Framework.AspNetCore.UnifyResult;
using E.ABP.Framework.Core;

namespace E.ABP.Framework.AspNetCore
{
    /// <summary>
    /// E.ABP框架ASP.NET Core模块
    /// </summary>
    [DependsOn(typeof(EABPFrameworkCoreModule))]
    public class EABPFrameworkAspNetCoreModule : AbpModule
    {
        /// <summary>
        /// 配置服务后的处理
        /// </summary>
        public override void PostConfigureServices(ServiceConfigurationContext context)
        {
            var services = context.Services;

            // 替换默认的WebClientInfoProvider为支持代理的实现
            services.Replace(new ServiceDescriptor(
                typeof(IWebClientInfoProvider),
                typeof(RealIpHttpContextWebClientInfoProvider), 
                ServiceLifetime.Transient));
            services.AddFurionUnifyResultApi();
        }
    }
}
