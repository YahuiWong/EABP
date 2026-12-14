using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.SaasManagement.Domain.Shared;

namespace E.ABP.Modules.SaasManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesSaasManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesSaasManagementApplicationContractsModule : AbpModule
{
}
