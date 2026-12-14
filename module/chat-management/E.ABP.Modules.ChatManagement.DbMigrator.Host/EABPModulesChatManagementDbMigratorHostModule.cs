using E.ABP.Framework.DbMigrator;
using E.ABP.Modules.ChatManagement.SqlSugarCore;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Autofac;
using Volo.Abp.EventBus.RabbitMq;

namespace E.ABP.Modules.ChatManagement.DbMigrator.Host;

[DependsOn(
    typeof(EABPFrameworkDbMigratorModule),
    typeof(EABPModulesChatManagementSqlSugarCoreModule),
    typeof(AbpEventBusRabbitMqModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpAutofacModule)
)]
public class EABPModulesChatManagementDbMigratorHostModule : AbpModule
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
