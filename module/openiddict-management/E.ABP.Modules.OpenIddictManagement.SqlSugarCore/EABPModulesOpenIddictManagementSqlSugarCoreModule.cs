using E.ABP.Framework.SqlSugarCore;
using E.ABP.Modules.OpenIddictManagement.Domain;
using E.ABP.Modules.OpenIddictManagement.Domain.Repositories;
using E.ABP.Modules.OpenIddictManagement.SqlSugarCore.Stores;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace E.ABP.Modules.OpenIddictManagement.SqlSugarCore;

[DependsOn(
    typeof(EABPModulesOpenIddictManagementDomainModule),
    typeof(EABPFrameworkSqlSugarCoreModule))]
public class EABPModulesOpenIddictManagementSqlSugarCoreModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.Replace(ServiceDescriptor.Transient<IOpenIddictClientStore, SqlSugarOpenIddictClientStore>());
        context.Services.Replace(ServiceDescriptor.Transient<IOpenIddictScopeStore, SqlSugarOpenIddictScopeStore>());
    }
}
