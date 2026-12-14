using E.ABP.Modules.LanguageManagement.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.LanguageManagement.Domain;

[DependsOn(
    typeof(EABPModulesLanguageManagementDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesLanguageManagementDomainModule : AbpModule
{
}
