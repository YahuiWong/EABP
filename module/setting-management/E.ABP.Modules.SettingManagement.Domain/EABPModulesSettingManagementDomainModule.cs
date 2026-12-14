using E.ABP.Modules.SettingManagement.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.SettingManagement.Domain;

[DependsOn(
    typeof(EABPModulesSettingManagementDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesSettingManagementDomainModule : AbpModule
{
}
