using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.SagaManagement.Domain.Shared;

namespace E.ABP.Modules.SagaManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesSagaManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesSagaManagementApplicationContractsModule : AbpModule
{
}
