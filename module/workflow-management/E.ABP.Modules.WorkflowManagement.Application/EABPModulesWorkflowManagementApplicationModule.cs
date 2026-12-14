using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.WorkflowManagement.Application.Contracts;
using E.ABP.Modules.WorkflowManagement.Domain;

namespace E.ABP.Modules.WorkflowManagement.Application;

[DependsOn(
    typeof(EABPModulesWorkflowManagementApplicationContractsModule),
    typeof(EABPModulesWorkflowManagementDomainModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesWorkflowManagementApplicationModule : AbpModule
{
}
