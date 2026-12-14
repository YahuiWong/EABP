using E.ABP.Framework.Ddd.Application;
using E.ABP.Framework.EventBus;
using E.ABP.Modules.TenantManagement.Application.Contracts;
using E.ABP.Modules.TenantManagement.Domain;

namespace E.ABP.Modules.TenantManagement.Application;

[DependsOn(
    typeof(EABPModulesTenantManagementApplicationContractsModule),
    typeof(EABPModulesTenantManagementDomainModule),
    typeof(EABPFrameworkEventBusModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesTenantManagementApplicationModule : AbpModule
{
}
