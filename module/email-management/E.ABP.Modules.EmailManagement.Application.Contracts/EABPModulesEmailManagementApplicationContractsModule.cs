using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.EmailManagement.Domain.Shared;

namespace E.ABP.Modules.EmailManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesEmailManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesEmailManagementApplicationContractsModule : AbpModule
{
}
