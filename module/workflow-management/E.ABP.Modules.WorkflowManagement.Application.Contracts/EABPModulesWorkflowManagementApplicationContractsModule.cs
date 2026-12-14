using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Modules.WorkflowManagement.Domain.Shared;

namespace E.ABP.Modules.WorkflowManagement.Application.Contracts;

[DependsOn(
    typeof(EABPModulesWorkflowManagementDomainSharedModule),
    typeof(EABPFrameworkDddApplicationContractsModule))]
public class EABPModulesWorkflowManagementApplicationContractsModule : AbpModule
{
}
