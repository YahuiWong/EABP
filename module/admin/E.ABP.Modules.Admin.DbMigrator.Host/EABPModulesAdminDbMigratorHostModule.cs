using E.ABP.Framework.DbMigrator;
using E.ABP.Modules.AdminManagement.SqlSugarCore;
using E.ABP.Modules.ChatManagement.SqlSugarCore;
using E.ABP.Modules.GdprManagement.SqlSugarCore;
using E.ABP.Modules.AuditLogging.SqlSugarCore;
using E.ABP.Modules.BpmManagement.SqlSugarCore;
using E.ABP.Modules.EmailManagement.SqlSugarCore;
using E.ABP.Modules.FeatureManagement.SqlSugarCore;
using E.ABP.Modules.FileManagement.SqlSugarCore;
using E.ABP.Modules.IdentityManagement.SqlSugarCore;
using E.ABP.Modules.LanguageManagement.SqlSugarCore;
using E.ABP.Modules.NotificationManagement.SqlSugarCore;
using E.ABP.Modules.OpenIddictManagement.SqlSugarCore;
using E.ABP.Modules.PaymentManagement.SqlSugarCore;
using E.ABP.Modules.ReportManagement.SqlSugarCore;
using E.ABP.Modules.SaasManagement.SqlSugarCore;
using E.ABP.Modules.SagaManagement.SqlSugarCore;
using E.ABP.Modules.SettingManagement.SqlSugarCore;
using E.ABP.Modules.TenantManagement.SqlSugarCore;
using E.ABP.Modules.TextTemplateManagement.SqlSugarCore;
using E.ABP.Modules.WorkflowManagement.SqlSugarCore;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Serilog;
using Volo.Abp.Autofac;
using Volo.Abp.EventBus.RabbitMq;

namespace E.ABP.Modules.Admin.DbMigrator.Host;

[DependsOn(
    typeof(EABPFrameworkDbMigratorModule),
    typeof(EABPModulesTenantManagementSqlSugarCoreModule),
    typeof(EABPModulesIdentityManagementSqlSugarCoreModule),
    typeof(EABPModulesAdminManagementSqlSugarCoreModule),
    typeof(EABPModulesChatManagementSqlSugarCoreModule),
    typeof(EABPModulesGdprManagementSqlSugarCoreModule),
    typeof(EABPModulesSettingManagementSqlSugarCoreModule),
    typeof(EABPModulesNotificationManagementSqlSugarCoreModule),
    typeof(EABPModulesFeatureManagementSqlSugarCoreModule),
    typeof(EABPModulesLanguageManagementSqlSugarCoreModule),
    typeof(EABPModulesOpenIddictManagementSqlSugarCoreModule),
    typeof(EABPModulesPaymentManagementSqlSugarCoreModule),
    typeof(EABPModulesReportManagementSqlSugarCoreModule),
    typeof(EABPModulesSaasManagementSqlSugarCoreModule),
    typeof(EABPModulesSagaManagementSqlSugarCoreModule),
    typeof(EABPModulesTextTemplateManagementSqlSugarCoreModule),
    typeof(EABPModulesWorkflowManagementSqlSugarCoreModule),
    typeof(EABPModulesBpmManagementSqlSugarCoreModule),
    typeof(EABPModulesAuditLoggingSqlSugarCoreModule),
    typeof(EABPModulesFileManagementSqlSugarCoreModule),
    typeof(EABPModulesEmailManagementSqlSugarCoreModule),
    typeof(AbpEventBusRabbitMqModule),
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpAspNetCoreSerilogModule),
    typeof(AbpAutofacModule)
)]
public class EABPModulesAdminDbMigratorHostModule : AbpModule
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
