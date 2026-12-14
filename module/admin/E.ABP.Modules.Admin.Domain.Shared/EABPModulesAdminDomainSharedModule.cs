using E.ABP.Framework.Rbac.Domain.Shared;
using E.ABP.Framework.Rbac.Domain.Shared.Resources;
using E.ABP.Modules.IdentityManagement.Domain.Shared;
using E.ABP.Modules.Admin.Domain.Shared.Resources;
using Volo.Abp.Domain;

namespace E.ABP.Modules.Admin.Domain.Shared;

[DependsOn(
    typeof(EABPModulesIdentityManagementDomainSharedModule),
    typeof(AbpDddDomainSharedModule))]
public class EABPModulesAdminDomainSharedModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        Configure<RbacResourceDefinitionContributorDiscoveryOptions>(options =>
        {
            options.Assemblies.Add(typeof(EABPModulesAdminDomainSharedModule).Assembly);
            options.DefinitionProviders.Add(typeof(AdminResourceDefinitionProvider));
        });
    }
}
