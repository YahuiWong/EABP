using E.ABP.Framework.Ddd.Application;
using E.ABP.Modules.NotificationManagement.Application.Contracts;
using E.ABP.Modules.NotificationManagement.Application.Services;
using E.ABP.Modules.NotificationManagement.Domain;
using E.ABP.Modules.NotificationManagement.Domain.Repositories;
using Microsoft.Extensions.DependencyInjection;
using E.ABP.Framework.WebSocket;

namespace E.ABP.Modules.NotificationManagement.Application;

[DependsOn(
    typeof(EABPModulesNotificationManagementApplicationContractsModule),
    typeof(EABPModulesNotificationManagementDomainModule),
    typeof(EABPFrameworkWebSocketModule),
    typeof(EABPFrameworkDddApplicationModule))]
public class EABPModulesNotificationManagementApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddSingleton<INotificationStore, InMemoryNotificationStore>();
    }
}
