using E.ABP.Framework.Mapster;
using E.ABP.Framework.Rbac.Domain.Authorization;
using E.ABP.Framework.Rbac.Domain.DistributedLocking;
using E.ABP.Framework.Rbac.Domain.Operlog;
using E.ABP.Framework.Rbac.Domain.Shared.Options;
using E.ABP.Modules.IdentityManagement.Domain.Shared;
using E.Framework.Caching.FreeRedis;
using Medallion.Threading;
using Medallion.Threading.Redis;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using Volo.Abp.Caching;
using Volo.Abp.DistributedLocking;
using Volo.Abp.Domain;
using Volo.Abp.Imaging;
using Volo.Abp.Modularity;

namespace E.ABP.Modules.IdentityManagement.Domain;

[DependsOn(
    typeof(EABPModulesIdentityManagementDomainSharedModule),
    typeof(EABPFrameworkCachingFreeRedisModule),
    typeof(AbpDddDomainModule),
    typeof(AbpCachingModule),
    typeof(AbpImagingImageSharpModule),
    typeof(AbpDistributedLockingModule),
    typeof(EABPFrameworkMapsterModule),
    typeof(AbpDddDomainModule),
    typeof(AbpCachingModule)
)]
public class EABPModulesIdentityManagementDomainModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<RefreshTokenMiddleware>();
    }

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var service = context.Services;
        var configuration = context.Services.GetConfiguration();

        service.AddControllers(options =>
        {
            options.Filters.Add<PermissionGlobalAttribute>();
            options.Filters.Add<OperLogGlobalAttribute>();
        });

        Configure<AliyunOptions>(configuration.GetSection(nameof(AliyunOptions)));

        context.Services.AddSingleton<IDistributedLockProvider>(sp =>
        {
            var redisEnabled = bool.TryParse(configuration["Redis:IsEnabled"], out var isEnabled) && isEnabled;
            var redisConfiguration = configuration["Redis:Configuration"];

            if (redisEnabled && !string.IsNullOrWhiteSpace(redisConfiguration))
            {
                var connection = ConnectionMultiplexer.Connect(redisConfiguration);
                return new RedisDistributedSynchronizationProvider(connection.GetDatabase());
            }

            return new InMemoryDistributedLockProvider();
        });
    }
}
