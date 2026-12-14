using E.ABP.Framework.BackgroundWorkers.Hangfire;
using E.ABP.Framework.Cacheings.FreeRedis;
using Hangfire;
using Volo.Abp.Autofac;
using Volo.Abp.BackgroundJobs;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Modularity;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Framework.Cacheings.FreeRedis.Test;


[DependsOn(
    typeof(AbpBackgroundJobsModule),
    typeof(AbpAutofacModule),
    typeof(AbpTestBaseModule)
)]
public class EABPFrameworkBackgroundWorkersHangfireTestModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<AbpBackgroundWorkerOptions> (options =>
        {
            options.IsEnabled = false; //禁用作业执行
        });
    }

    public async override Task OnApplicationInitializationAsync(ApplicationInitializationContext context)
    {
        var env = context.GetEnvironment();
        var app = context.GetApplicationBuilder();
        app.UseHangfireDashboard();
    }
}