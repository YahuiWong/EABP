using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.LanguageManagement.Application.Contracts;
using E.ABP.Modules.LanguageManagement.Application.Services;
using E.ABP.Modules.LanguageManagement.Domain;
using E.ABP.Modules.LanguageManagement.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace E.ABP.Modules.LanguageManagement.Application;

[DependsOn(
    typeof(EABPModulesLanguageManagementApplicationContractsModule),
    typeof(EABPModulesLanguageManagementDomainModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesLanguageManagementApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<ILanguageTextStore, InMemoryLanguageTextStore>();
        context.Services.AddSingleton<LanguageRuntimeCache>();
    }
}
