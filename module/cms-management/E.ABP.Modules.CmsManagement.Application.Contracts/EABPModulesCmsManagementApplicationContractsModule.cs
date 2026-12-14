using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.CmsManagement.Domain.Shared;

namespace E.ABP.Modules.CmsManagement.Application.Contracts;

[DependsOn(
    typeof(EABPFrameworkDddApplicationContractsModule),
    typeof(EABPModulesCmsManagementDomainSharedModule)
)]
public class EABPModulesCmsManagementApplicationContractsModule : AbpModule
{
}
