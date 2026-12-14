using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.CmsManagement.Application.Contracts;
using E.ABP.Modules.CmsManagement.Domain;

namespace E.ABP.Modules.CmsManagement.Application;

[DependsOn(
    typeof(EABPFrameworkDddApplicationModule),
    typeof(EABPModulesCmsManagementApplicationContractsModule),
    typeof(EABPModulesCmsManagementDomainModule)
)]
public class EABPModulesCmsManagementApplicationModule : AbpModule
{
}
