using E.ABP.Modules.TextTemplateManagement.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.TextTemplateManagement.Domain;

[DependsOn(
    typeof(EABPModulesTextTemplateManagementDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesTextTemplateManagementDomainModule : AbpModule
{
}
