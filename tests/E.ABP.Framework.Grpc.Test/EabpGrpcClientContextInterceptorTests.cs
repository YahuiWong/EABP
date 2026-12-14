using System.Security.Claims;
using System.Text;
using E.ABP.Framework.Grpc.Interceptors;
using E.ABP.Framework.Grpc.Options;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Shouldly;

namespace E.ABP.Framework.Grpc.Test;

public class EabpGrpcClientContextInterceptorTests
{
    [Fact]
    public async Task AsyncUnaryCall_Should_Inject_Tenant_User_And_Correlation_Headers()
    {
        var tenantId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var options = Microsoft.Extensions.Options.Options.Create(new GrpcCommunicationOptions());

        var principal = new ClaimsPrincipal(
            new ClaimsIdentity(
                new[]
                {
                    new Claim("tenant_id", tenantId.ToString("D")),
                    new Claim(ClaimTypes.NameIdentifier, userId.ToString("D"))
                },
                "TestAuth"));

        var httpContext = new DefaultHttpContext
        {
            TraceIdentifier = "trace-id-for-test",
            User = principal
        };

        var httpContextAccessor = new HttpContextAccessor
        {
            HttpContext = httpContext
        };

        var interceptor = new EabpGrpcClientContextInterceptor(options, httpContextAccessor);

        ClientInterceptorContext<string, string> capturedContext = default!;
        var method = new Method<string, string>(
            MethodType.Unary,
            "eabp.cms.v1.CmsRealtimeQuery",
            "GetSummary",
            Marshallers.Create(
                input => Encoding.UTF8.GetBytes(input ?? string.Empty),
                data => Encoding.UTF8.GetString(data)),
            Marshallers.Create(
                input => Encoding.UTF8.GetBytes(input ?? string.Empty),
                data => Encoding.UTF8.GetString(data)));

        var context = new ClientInterceptorContext<string, string>(method, "127.0.0.1", new CallOptions());
        var call = interceptor.AsyncUnaryCall(
            "request",
            context,
            (request, nextContext) =>
            {
                capturedContext = nextContext;
                return new AsyncUnaryCall<string>(
                    Task.FromResult("ok"),
                    Task.FromResult(new Metadata()),
                    () => Status.DefaultSuccess,
                    () => new Metadata(),
                    () => { });
            });

        (await call.ResponseAsync).ShouldBe("ok");
        var headers = capturedContext.Options.Headers;
        headers.ShouldNotBeNull();
        headers!.GetValue("x-eabp-tenant-id").ShouldBe(tenantId.ToString("D"));
        headers.GetValue("x-eabp-user-id").ShouldBe(userId.ToString("D"));
        headers.GetValue("x-eabp-correlation-id").ShouldBe("trace-id-for-test");
    }
}

internal static class MetadataExtensions
{
    public static string? GetValue(this Metadata headers, string key)
    {
        return headers.FirstOrDefault(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase))?.Value;
    }
}
