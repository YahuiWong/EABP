using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.FeatureManagement.Application.Contracts;
using E.ABP.Modules.FeatureManagement.Application.Services;
using E.ABP.Modules.FeatureManagement.Domain;
using E.ABP.Modules.FeatureManagement.Domain.Providers;
using Microsoft.Extensions.DependencyInjection;

namespace E.ABP.Modules.FeatureManagement.Application;

[DependsOn(
    typeof(EABPModulesFeatureManagementApplicationContractsModule),
    typeof(EABPModulesFeatureManagementDomainModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesFeatureManagementApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<IFeatureDefinitionProvider, DefaultFeatureDefinitionProvider>();
    }
}
