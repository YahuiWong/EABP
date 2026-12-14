using E.ABP.Framework.Email;
using Volo.Abp.Domain;

namespace E.ABP.Modules.EmailManagement.Domain.Shared;

[DependsOn(
    typeof(AbpDddDomainSharedModule),
    typeof(EABPFrameworkEmailModule))]
public class EABPModulesEmailManagementDomainSharedModule : AbpModule
{
}
