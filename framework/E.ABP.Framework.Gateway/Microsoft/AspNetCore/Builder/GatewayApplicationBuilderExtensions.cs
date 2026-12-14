using Microsoft.AspNetCore.Builder;

namespace E.ABP.Framework.Gateway.Microsoft.AspNetCore.Builder;

public static class GatewayApplicationBuilderExtensions
{
    public static IApplicationBuilder UseEabpGatewayErrorHandling(this IApplicationBuilder app)
    {
        return app.UseMiddleware<GatewayErrorHandlingMiddleware>();
    }
}
