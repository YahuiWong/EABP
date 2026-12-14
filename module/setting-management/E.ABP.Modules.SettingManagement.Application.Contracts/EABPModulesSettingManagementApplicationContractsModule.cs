using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.SettingManagement.Domain.Shared;

namespace E.ABP.Modules.SettingManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesSettingManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesSettingManagementApplicationContractsModule : AbpModule
{
}
