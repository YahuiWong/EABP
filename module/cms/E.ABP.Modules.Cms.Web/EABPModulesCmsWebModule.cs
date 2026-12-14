using E.ABP.Framework.AspNetCore;
using E.ABP.Framework.Grpc;
using E.ABP.Framework.Grpc.Extensions;
using E.ABP.Modules.Cms.Web.Grpc;
using E.ABP.Modules.CmsManagement.Application;
using E.ABP.Modules.CmsManagement.SqlSugarCore;
using E.ABP.Modules.TenantManagement.SqlSugarCore;
using Grpc.AspNetCore.Web;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Autofac;
using Volo.Abp.EventBus.RabbitMq;

namespace E.ABP.Modules.Cms.Web;

[DependsOn(
    typeof(EABPFrameworkAspNetCoreModule),
    typeof(EABPFrameworkGrpcModule),
    typeof(EABPModulesCmsManagementApplicationModule),
    typeof(EABPModulesCmsManagementSqlSugarCoreModule),
    typeof(EABPModulesTenantManagementSqlSugarCoreModule),
    typeof(AbpEventBusRabbitMqModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpAutofacModule)
)]
public class EABPModulesCmsWebModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddEabpGrpcServer();
    }

    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers.Create(
                typeof(EABPModulesCmsManagementApplicationModule).Assembly,
                controllerOptions => controllerOptions.RemoteServiceName = "cmsManagement");

            options.ConventionalControllers.ConventionalControllerSettings
                .ForEach(x => x.RootPath = "api/app");
        });
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();

        app.UseRouting();
        app.UseGrpcWeb();
        app.UseAuthorization();
        app.UseAbpSerilogEnrichers();
        app.UseConfiguredEndpoints(endpoints =>
        {
            endpoints.MapGrpcService<CmsRealtimeQueryGrpcService>().EnableGrpcWeb();
            endpoints.MapControllers();
        });
    }
}
