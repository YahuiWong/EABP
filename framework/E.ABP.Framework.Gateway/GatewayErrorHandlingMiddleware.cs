using System.Text.Json;
using Microsoft.AspNetCore.Http;

namespace E.ABP.Framework.Gateway;

public class GatewayErrorHandlingMiddleware
{
    private readonly RequestDelegate _next;

    public GatewayErrorHandlingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);

            if (context.Response.HasStarted || context.Response.StatusCode < 500)
            {
                return;
            }

            await WriteGatewayErrorAsync(context, "Downstream service execution failed.");
        }
        catch (Exception ex)
        {
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = StatusCodes.Status502BadGateway;
                await WriteGatewayErrorAsync(context, ex.Message);
            }
        }
    }

    private static Task WriteGatewayErrorAsync(HttpContext context, string message)
    {
        context.Response.ContentType = "application/json; charset=utf-8";
        var payload = new
        {
            success = false,
            code = context.Response.StatusCode,
            message,
            traceId = context.TraceIdentifier
        };

        return context.Response.WriteAsync(JsonSerializer.Serialize(payload));
    }
}
