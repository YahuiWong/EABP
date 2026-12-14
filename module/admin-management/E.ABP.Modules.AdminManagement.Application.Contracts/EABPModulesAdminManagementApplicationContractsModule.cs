using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.IdentityManagement.Domain.Shared;

namespace E.ABP.Modules.AdminManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesIdentityManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesAdminManagementApplicationContractsModule : AbpModule
{
}
