using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.SaasManagement.Application.Contracts;
using E.ABP.Modules.SaasManagement.Application.Services;
using E.ABP.Modules.SaasManagement.Domain;
using E.ABP.Modules.SaasManagement.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace E.ABP.Modules.SaasManagement.Application;

[DependsOn(
    typeof(EABPModulesSaasManagementApplicationContractsModule),
    typeof(EABPModulesSaasManagementDomainModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesSaasManagementApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<ISaasPlanStore, InMemorySaasPlanStore>();
        context.Services.AddSingleton<ITenantSubscriptionStore, InMemoryTenantSubscriptionStore>();
        context.Services.AddSingleton<ITenantUsageStore, InMemoryTenantUsageStore>();
        context.Services.AddSingleton<ISaasBillingRecordStore, InMemorySaasBillingRecordStore>();
    }
}
