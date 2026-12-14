using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.FileManagement.Domain.Shared;

namespace E.ABP.Modules.FileManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesFileManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesFileManagementApplicationContractsModule : AbpModule
{
}
