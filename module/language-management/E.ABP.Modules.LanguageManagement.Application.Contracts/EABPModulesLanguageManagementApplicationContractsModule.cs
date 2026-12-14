using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.LanguageManagement.Domain.Shared;

namespace E.ABP.Modules.LanguageManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesLanguageManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesLanguageManagementApplicationContractsModule : AbpModule
{
}
