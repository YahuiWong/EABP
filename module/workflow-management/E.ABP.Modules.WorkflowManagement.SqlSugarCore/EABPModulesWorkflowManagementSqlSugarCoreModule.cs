using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.WorkflowManagement.Domain;
using E.ABP.Modules.WorkflowManagement.Domain.Repositories;
using E.ABP.Modules.WorkflowManagement.SqlSugarCore.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Modules.WorkflowManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesWorkflowManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesWorkflowManagementSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<IWorkflowDefinitionStore, SqlSugarWorkflowDefinitionStore>());
    }
}
