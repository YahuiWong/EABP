using E.ABP.Modules.OpenIddictManagement.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.OpenIddictManagement.Domain;

[DependsOn(
    typeof(EABPModulesOpenIddictManagementDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesOpenIddictManagementDomainModule : AbpModule
{
}
