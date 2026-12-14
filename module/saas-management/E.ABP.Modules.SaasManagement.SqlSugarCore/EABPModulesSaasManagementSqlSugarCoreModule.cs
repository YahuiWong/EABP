using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.SaasManagement.Domain;
using E.ABP.Modules.SaasManagement.Domain.Repositories;
using E.ABP.Modules.SaasManagement.SqlSugarCore.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Modules.SaasManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesSaasManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesSaasManagementSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<ISaasPlanStore, SqlSugarSaasPlanStore>());
        context.Services.Replace(ServiceDescriptor.Transient<ITenantSubscriptionStore, SqlSugarTenantSubscriptionStore>());
        context.Services.Replace(ServiceDescriptor.Transient<ITenantUsageStore, SqlSugarTenantUsageStore>());
        context.Services.Replace(ServiceDescriptor.Transient<ISaasBillingRecordStore, SqlSugarSaasBillingRecordStore>());
    }
}
