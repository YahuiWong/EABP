using E.ABP.Modules.SagaManagement.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.SagaManagement.Domain;

[DependsOn(
    typeof(EABPModulesSagaManagementDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesSagaManagementDomainModule : AbpModule
{
}
