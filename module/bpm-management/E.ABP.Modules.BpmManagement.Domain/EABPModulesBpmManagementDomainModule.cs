using E.ABP.Modules.BpmManagement.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.BpmManagement.Domain;

[DependsOn(
    typeof(EABPModulesBpmManagementDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesBpmManagementDomainModule : AbpModule
{
}
