using E.ABP.Framework.Grpc.Context;
using E.ABP.Framework.Grpc.Options;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Microsoft.Extensions.Options;

namespace E.ABP.Framework.Grpc.Interceptors;

public sealed class EabpGrpcServerContextInterceptor : Interceptor
{
    private readonly GrpcCommunicationOptions _options;
    private readonly IGrpcRequestContextAccessor _grpcRequestContextAccessor;

    public EabpGrpcServerContextInterceptor(
        IOptions<GrpcCommunicationOptions> options,
        IGrpcRequestContextAccessor grpcRequestContextAccessor)
    {
        _grpcRequestContextAccessor = grpcRequestContextAccessor;
        _options = options.Value;
    }

    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        var oldContext = _grpcRequestContextAccessor.Current;
        _grpcRequestContextAccessor.Current = BuildContext(context);
        try
        {
            return await continuation(request, context);
        }
        finally
        {
            _grpcRequestContextAccessor.Current = oldContext;
        }
    }

    private GrpcRequestContext BuildContext(ServerCallContext context)
    {
        return new GrpcRequestContext
        {
            TenantId = GetValue(context.RequestHeaders, _options.TenantIdHeaderName),
            UserId = GetValue(context.RequestHeaders, _options.UserIdHeaderName),
            CorrelationId = GetValue(context.RequestHeaders, _options.CorrelationIdHeaderName)
        };
    }

    private static string? GetValue(Metadata headers, string key)
    {
        if (string.IsNullOrWhiteSpace(key))
        {
            return null;
        }

        return headers.FirstOrDefault(x => string.Equals(x.Key, key, StringComparison.OrdinalIgnoreCase))?.Value;
    }
}
