using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.TenantManagement.Domain.Shared;

namespace E.ABP.Modules.TenantManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesTenantManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesTenantManagementApplicationContractsModule : AbpModule
{
}
