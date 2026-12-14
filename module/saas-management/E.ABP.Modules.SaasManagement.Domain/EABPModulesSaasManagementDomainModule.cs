using E.ABP.Modules.SaasManagement.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.SaasManagement.Domain;

[DependsOn(
    typeof(EABPModulesSaasManagementDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesSaasManagementDomainModule : AbpModule
{
}
