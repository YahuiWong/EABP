using E.ABP.Modules.EmailManagement.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.EmailManagement.Domain;

[DependsOn(
    typeof(EABPModulesEmailManagementDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesEmailManagementDomainModule : AbpModule
{
}
