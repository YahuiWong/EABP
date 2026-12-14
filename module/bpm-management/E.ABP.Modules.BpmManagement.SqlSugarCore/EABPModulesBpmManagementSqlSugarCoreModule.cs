using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.BpmManagement.Domain;
using E.ABP.Modules.BpmManagement.Domain.Repositories;
using E.ABP.Modules.BpmManagement.SqlSugarCore.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Modules.BpmManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesBpmManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesBpmManagementSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<IBpmProcessDefinitionStore, SqlSugarBpmProcessDefinitionStore>());
    }
}
