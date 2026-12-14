using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.TextTemplateManagement.Application.Contracts;
using E.ABP.Modules.TextTemplateManagement.Application.Services;
using E.ABP.Modules.TextTemplateManagement.Domain;
using E.ABP.Modules.TextTemplateManagement.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace E.ABP.Modules.TextTemplateManagement.Application;

[DependsOn(
    typeof(EABPModulesTextTemplateManagementApplicationContractsModule),
    typeof(EABPModulesTextTemplateManagementDomainModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesTextTemplateManagementApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<ITextTemplateDefinitionStore, InMemoryTextTemplateDefinitionStore>();
        context.Services.AddSingleton<ITextTemplateContentStore, InMemoryTextTemplateContentStore>();
    }
}
