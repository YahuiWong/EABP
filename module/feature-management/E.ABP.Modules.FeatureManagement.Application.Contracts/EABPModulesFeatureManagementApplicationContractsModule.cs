using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.FeatureManagement.Domain.Shared;

namespace E.ABP.Modules.FeatureManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesFeatureManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesFeatureManagementApplicationContractsModule : AbpModule
{
}
