using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.SagaManagement.Application.Contracts;
using E.ABP.Modules.SagaManagement.Application.Options;
using E.ABP.Modules.SagaManagement.Application.Services;
using E.ABP.Modules.SagaManagement.Domain;
using E.ABP.Modules.SagaManagement.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;

namespace E.ABP.Modules.SagaManagement.Application;

[DependsOn(
    typeof(EABPModulesSagaManagementApplicationContractsModule),
    typeof(EABPModulesSagaManagementDomainModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesSagaManagementApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        Configure<SagaDemoOptions>(configuration.GetSection("SagaDemo"));

        context.Services.AddSingleton<ISagaStateStore, InMemorySagaStateStore>();
        context.Services.AddTransient<ISagaEventPublisher, DaprSagaEventPublisher>();
        context.Services.AddTransient<ISagaOrchestrator, SagaOrchestrator>();
    }
}
