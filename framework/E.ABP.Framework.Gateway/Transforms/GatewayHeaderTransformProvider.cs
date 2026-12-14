using Microsoft.Extensions.Options;
using E.ABP.Framework.Gateway.Options;
using Yarp.ReverseProxy.Transforms;
using Yarp.ReverseProxy.Transforms.Builder;

namespace E.ABP.Framework.Gateway.Transforms;

public class GatewayHeaderTransformProvider : ITransformProvider
{
    private readonly EabpGatewayOptions _options;

    public GatewayHeaderTransformProvider(IOptions<EabpGatewayOptions> options)
    {
        _options = options.Value;
    }

    public void ValidateRoute(TransformRouteValidationContext context)
    {
    }

    public void ValidateCluster(TransformClusterValidationContext context)
    {
    }

    public void Apply(TransformBuilderContext context)
    {
        context.AddRequestTransform(transformContext =>
        {
            var request = transformContext.HttpContext.Request;
            var proxyRequest = transformContext.ProxyRequest;

            if (!string.IsNullOrWhiteSpace(_options.TenantHeaderName) &&
                request.Headers.TryGetValue(_options.TenantHeaderName, out var tenant))
            {
                proxyRequest.Headers.Remove(_options.TenantHeaderName);
                proxyRequest.Headers.TryAddWithoutValidation(_options.TenantHeaderName, tenant.ToArray());
            }

            if (!string.IsNullOrWhiteSpace(_options.CorrelationHeaderName) &&
                request.Headers.TryGetValue(_options.CorrelationHeaderName, out var correlation))
            {
                proxyRequest.Headers.Remove(_options.CorrelationHeaderName);
                proxyRequest.Headers.TryAddWithoutValidation(_options.CorrelationHeaderName, correlation.ToArray());
            }

            if (_options.CopyAuthorizationHeader && request.Headers.TryGetValue("Authorization", out var authorization))
            {
                proxyRequest.Headers.Remove("Authorization");
                proxyRequest.Headers.TryAddWithoutValidation("Authorization", authorization.ToArray());
            }

            return ValueTask.CompletedTask;
        });
    }
}
