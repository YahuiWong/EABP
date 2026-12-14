using E.ABP.Framework.SqlSugarCore;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.TenantManagement.Domain;
using E.ABP.Modules.TenantManagement.SqlSugarCore.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Modules.TenantManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesTenantManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesTenantManagementSqlSugarCoreModule : AbpModule
{
    public override Task ConfigureServicesAsync(ServiceConfigurationContext context)
    {
        context.Services.TryAddEnumerable(
            ServiceDescriptor.Transient<ITenantRuntimeConfigContributor, TenantRuntimeConfigSqlSugarContributor>());

        return Task.CompletedTask;
    }
}
