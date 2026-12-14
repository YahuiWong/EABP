using E.ABP.Modules.FeatureManagement.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.FeatureManagement.Domain;

[DependsOn(
    typeof(EABPModulesFeatureManagementDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesFeatureManagementDomainModule : AbpModule
{
}
