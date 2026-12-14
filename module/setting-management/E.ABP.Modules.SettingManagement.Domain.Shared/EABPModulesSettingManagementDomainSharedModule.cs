using E.ABP.Framework.Settings;
using Volo.Abp.Domain;

namespace E.ABP.Modules.SettingManagement.Domain.Shared;

[DependsOn(
    typeof(AbpDddDomainSharedModule),
    typeof(EABPFrameworkSettingsModule))]
public class EABPModulesSettingManagementDomainSharedModule : AbpModule
{
}
