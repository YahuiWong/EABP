using E.ABP.Framework.AspNetCore;
using E.ABP.Modules.CmsManagement.Application;
using E.ABP.Modules.CmsManagement.SqlSugarCore;
using E.ABP.Modules.TenantManagement.SqlSugarCore;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Autofac;

namespace E.ABP.Modules.Cms.Site.Web;

[DependsOn(
    typeof(EABPFrameworkAspNetCoreModule),
    typeof(EABPModulesCmsManagementApplicationModule),
    typeof(EABPModulesCmsManagementSqlSugarCoreModule),
    typeof(EABPModulesTenantManagementSqlSugarCoreModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpAutofacModule)
)]
public class EABPModulesCmsSiteWebModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddControllersWithViews();
        context.Services.AddRouting(options => options.LowercaseUrls = true);
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();

        app.UseStaticFiles();
        app.UseRouting();
        app.UseAuthorization();
        app.UseAbpSerilogEnrichers();
        app.UseConfiguredEndpoints(endpoints =>
        {
            endpoints.MapControllerRoute(
                name: "cms-site-sitemap",
                pattern: "sitemap.xml",
                defaults: new { controller = "CmsSite", action = "Sitemap" });
            endpoints.MapControllerRoute(
                name: "cms-site-blog",
                pattern: "blog/{**slug}",
                defaults: new { controller = "CmsSite", action = "BlogPost" });
            endpoints.MapControllerRoute(
                name: "cms-site-home",
                pattern: string.Empty,
                defaults: new { controller = "CmsSite", action = "Home" });
            endpoints.MapControllerRoute(
                name: "cms-site-page",
                pattern: "{**slug}",
                defaults: new { controller = "CmsSite", action = "Page" });
        });
    }
}
