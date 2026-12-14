using E.ABP.Framework.Cacheings.FreeRedis;
using E.Framework.Caching.FreeRedis;
using Volo.Abp.Modularity;

namespace E.ABP.Framework.Cacheings.FreeRedis.Test;


[DependsOn(
    typeof(EABPFrameworkCachingFreeRedisModule)
    
)]
public class EabpFrameworkCacheingsFreeRedisTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
    }
}