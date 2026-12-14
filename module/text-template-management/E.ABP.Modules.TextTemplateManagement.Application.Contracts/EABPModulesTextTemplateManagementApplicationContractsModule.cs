using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.TextTemplateManagement.Domain.Shared;

namespace E.ABP.Modules.TextTemplateManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesTextTemplateManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesTextTemplateManagementApplicationContractsModule : AbpModule
{
}
