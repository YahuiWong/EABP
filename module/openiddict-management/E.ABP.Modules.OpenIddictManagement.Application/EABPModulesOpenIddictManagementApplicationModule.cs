using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.OpenIddictManagement.Application.Contracts;
using E.ABP.Modules.OpenIddictManagement.Application.Services;
using E.ABP.Modules.OpenIddictManagement.Domain;
using E.ABP.Modules.OpenIddictManagement.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace E.ABP.Modules.OpenIddictManagement.Application;

[DependsOn(
    typeof(EABPModulesOpenIddictManagementApplicationContractsModule),
    typeof(EABPModulesOpenIddictManagementDomainModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesOpenIddictManagementApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IOpenIddictClientStore, InMemoryOpenIddictClientStore>();
        context.Services.AddSingleton<IOpenIddictScopeStore, InMemoryOpenIddictScopeStore>();
    }
}
