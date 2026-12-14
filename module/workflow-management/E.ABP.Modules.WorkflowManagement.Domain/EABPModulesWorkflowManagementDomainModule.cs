using E.ABP.Modules.WorkflowManagement.Domain.Shared;
using Volo.Abp.Domain;

namespace E.ABP.Modules.WorkflowManagement.Domain;

[DependsOn(
    typeof(EABPModulesWorkflowManagementDomainSharedModule),
    typeof(AbpDddDomainModule))]
public class EABPModulesWorkflowManagementDomainModule : AbpModule
{
}
