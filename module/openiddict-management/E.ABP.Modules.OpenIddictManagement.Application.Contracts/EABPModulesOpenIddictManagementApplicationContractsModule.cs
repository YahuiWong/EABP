using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.OpenIddictManagement.Domain.Shared;

namespace E.ABP.Modules.OpenIddictManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesOpenIddictManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesOpenIddictManagementApplicationContractsModule : AbpModule
{
}
