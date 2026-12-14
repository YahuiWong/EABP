using E.ABP.Framework.EventBus;
using E.ABP.Framework.WebSocket;
using E.ABP.Modules.ChatManagement.Domain;
using Volo.Abp.EventBus.RabbitMq;
using Volo.Abp.Modularity;

namespace E.ABP.Modules.ChatManagement.Application;

[DependsOn(
    typeof(EABPModulesChatManagementDomainModule),
    typeof(EABPFrameworkWebSocketModule),
    typeof(EABPFrameworkEventBusModule),
    typeof(AbpEventBusRabbitMqModule)
)]
public class EABPModulesChatManagementApplicationModule : AbpModule
{
}
