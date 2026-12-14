using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.BpmManagement.Application.Contracts;
using E.ABP.Modules.BpmManagement.Domain;

namespace E.ABP.Modules.BpmManagement.Application;

[DependsOn(
    typeof(EABPModulesBpmManagementApplicationContractsModule),
    typeof(EABPModulesBpmManagementDomainModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesBpmManagementApplicationModule : AbpModule
{
}
