using E.ABP.Framework.DbMigrator;
using E.ABP.Modules.CmsManagement.SqlSugarCore;
using E.ABP.Modules.TenantManagement.SqlSugarCore;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Autofac;
using Volo.Abp.EventBus.RabbitMq;

namespace E.ABP.Modules.Cms.DbMigrator.Host;

[DependsOn(
    typeof(EABPFrameworkDbMigratorModule),
    typeof(EABPModulesTenantManagementSqlSugarCoreModule),
    typeof(EABPModulesCmsManagementSqlSugarCoreModule),
    typeof(AbpEventBusRabbitMqModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpAutofacModule)
)]
public class EABPModulesCmsDbMigratorHostModule : AbpModule
{
    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();
        app.UseRouting();
        app.UseConfiguredEndpoints(_ =>
        {
        });
    }
}
