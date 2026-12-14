using E.ABP.Framework.Rbac.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.IdentityManagement.Domain.Shared;

[DependsOn(
    typeof(EABPFrameworkRbacDomainSharedModule),
    typeof(AbpDddDomainSharedModule))]
public class EABPModulesIdentityManagementDomainSharedModule : AbpModule
{
}
