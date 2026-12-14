using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using E.ABP.Framework.Core;
using E.ABP.Framework.WebSocket.Options;
using E.ABP.Framework.WebSocket.Services;
using Volo.Abp.Caching;

namespace E.ABP.Framework.WebSocket;

[DependsOn(typeof(EABPFrameworkCoreModule), typeof(AbpCachingModule))]
public class EABPFrameworkWebSocketModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        var webSocketSection = configuration.GetSection("WebSocket");
        var fallbackSection = configuration.GetSection("Realtime");
        var hasWebSocketSection = webSocketSection.GetChildren().Any();
        Configure<WebSocketOptions>(hasWebSocketSection ? webSocketSection : fallbackSection);

        context.Services.TryAddSingleton<IWebSocketConnectionService, InMemoryWebSocketConnectionService>();
        context.Services.TryAddTransient<IWebSocketTicketService, InMemoryWebSocketTicketService>();
        context.Services.TryAddTransient<WebSocketEndpointHandler>();
    }
}
