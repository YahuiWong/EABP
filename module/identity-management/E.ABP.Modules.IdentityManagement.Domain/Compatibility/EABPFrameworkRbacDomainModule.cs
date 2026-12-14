using Volo.Abp.Modularity;

namespace E.ABP.Framework.Rbac.Domain;

[DependsOn(
    typeof(E.ABP.Modules.IdentityManagement.Domain.EABPModulesIdentityManagementDomainModule)
)]
public class EABPFrameworkRbacDomainModule: AbpModule
{
}
