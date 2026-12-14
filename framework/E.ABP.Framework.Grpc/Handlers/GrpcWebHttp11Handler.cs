using System.Net;

namespace E.ABP.Framework.Grpc.Handlers;

internal sealed class GrpcWebHttp11Handler : DelegatingHandler
{
    public GrpcWebHttp11Handler(HttpMessageHandler innerHandler)
        : base(innerHandler)
    {
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        request.Version = HttpVersion.Version11;
        request.VersionPolicy = HttpVersionPolicy.RequestVersionOrLower;
        return base.SendAsync(request, cancellationToken);
    }
}
