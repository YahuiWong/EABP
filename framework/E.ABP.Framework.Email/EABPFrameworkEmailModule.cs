using E.ABP.Framework.Settings;
using Volo.Abp.Domain;

namespace E.ABP.Framework.Email;

[DependsOn(
    typeof(AbpDddDomainSharedModule),
    typeof(EABPFrameworkSettingsModule))]
public class EABPFrameworkEmailModule : AbpModule
{
}
