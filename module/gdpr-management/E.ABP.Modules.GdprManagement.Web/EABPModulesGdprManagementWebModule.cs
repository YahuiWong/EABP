using E.ABP.Framework.AspNetCore;
using E.ABP.Modules.GdprManagement.Application;
using E.ABP.Modules.GdprManagement.SqlSugarCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Modularity;
using Volo.Abp.Autofac;
using Volo.Abp.Security.Claims;

namespace E.ABP.Modules.GdprManagement.Web;

[DependsOn(
    typeof(EABPModulesGdprManagementApplicationModule),
    typeof(EABPModulesGdprManagementSqlSugarCoreModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpAutofacModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(EABPFrameworkAspNetCoreModule)
)]
public class EABPModulesGdprManagementWebModule : AbpModule
{
    public override void PreConfigureServices(ServiceConfigurationContext context)
    {
        PreConfigure<AbpAspNetCoreMvcOptions>(options =>
        {
            options.ConventionalControllers.Create(
                typeof(EABPModulesGdprManagementApplicationModule).Assembly,
                opts => opts.RemoteServiceName = "gdprManagement");
        });
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        var env = context.GetEnvironment();

        app.UseCorrelationId();
        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAbpRequestLocalization();
        app.UseAuthorization();
        app.UseAuditing();
        app.UseAbpSerilogEnrichers();
        app.UseConfiguredEndpoints(endpoints => endpoints.MapControllers());
    }
}
