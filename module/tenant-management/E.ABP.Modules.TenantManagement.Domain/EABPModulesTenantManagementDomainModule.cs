using E.ABP.Modules.TenantManagement.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.TenantManagement.Domain;

[DependsOn(
    typeof(EABPModulesTenantManagementDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesTenantManagementDomainModule : AbpModule
{
}
