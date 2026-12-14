using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.SagaManagement.Domain;
using E.ABP.Modules.SagaManagement.Domain.Repositories;
using E.ABP.Modules.SagaManagement.SqlSugarCore.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Modules.SagaManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesSagaManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesSagaManagementSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<ISagaStateStore, SqlSugarSagaStateStore>());
    }
}
