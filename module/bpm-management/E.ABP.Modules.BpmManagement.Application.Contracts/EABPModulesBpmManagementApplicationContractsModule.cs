using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.BpmManagement.Domain.Shared;

namespace E.ABP.Modules.BpmManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesBpmManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesBpmManagementApplicationContractsModule : AbpModule
{
}
