using System.Diagnostics;
using System.Security.Claims;
using E.ABP.Framework.Grpc.Options;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace E.ABP.Framework.Grpc.Interceptors;

public sealed class EabpGrpcClientContextInterceptor : Interceptor
{
    private readonly GrpcCommunicationOptions _options;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public EabpGrpcClientContextInterceptor(
        IOptions<GrpcCommunicationOptions> options,
        IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
        _options = options.Value;
    }

    public override AsyncUnaryCall<TResponse> AsyncUnaryCall<TRequest, TResponse>(
        TRequest request,
        ClientInterceptorContext<TRequest, TResponse> context,
        AsyncUnaryCallContinuation<TRequest, TResponse> continuation)
    {
        var nextContext = new ClientInterceptorContext<TRequest, TResponse>(
            context.Method,
            context.Host,
            context.Options.WithHeaders(BuildHeaders(context.Options.Headers)));

        return continuation(request, nextContext);
    }

    private Metadata BuildHeaders(Metadata? existingHeaders)
    {
        var headers = new Metadata();
        if (existingHeaders is not null)
        {
            foreach (var existingHeader in existingHeaders)
            {
                if (existingHeader.IsBinary)
                {
                    headers.Add(existingHeader.Key, existingHeader.ValueBytes);
                }
                else
                {
                    headers.Add(existingHeader.Key, existingHeader.Value);
                }
            }
        }

        var httpContext = _httpContextAccessor.HttpContext;

        var tenantId = httpContext?.Request.Headers[_options.TenantIdHeaderName].FirstOrDefault()
                       ?? httpContext?.User.FindFirstValue("tenant_id")
                       ?? httpContext?.User.FindFirstValue("tenantid");
        var userId = httpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier)
                     ?? httpContext?.User.FindFirstValue("sub");

        AppendIfMissing(headers, _options.TenantIdHeaderName, tenantId);
        AppendIfMissing(headers, _options.UserIdHeaderName, userId);

        var correlationId = Activity.Current?.TraceId.ToString();
        if (string.IsNullOrWhiteSpace(correlationId))
        {
            correlationId = httpContext?.TraceIdentifier;
        }

        AppendIfMissing(headers, _options.CorrelationIdHeaderName, correlationId);
        return headers;
    }

    private static void AppendIfMissing(Metadata headers, string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(key) || string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (headers.Any(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        headers.Add(key, value);
    }
}
