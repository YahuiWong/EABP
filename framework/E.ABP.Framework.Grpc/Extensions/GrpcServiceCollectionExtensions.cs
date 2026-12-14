using E.ABP.Framework.Grpc.Interceptors;
using E.ABP.Framework.Grpc.Handlers;
using Grpc.Net.Client.Web;
using Grpc.Net.ClientFactory;
using Microsoft.Extensions.DependencyInjection;

namespace E.ABP.Framework.Grpc.Extensions;

public static class GrpcServiceCollectionExtensions
{
    public static IServiceCollection AddEabpGrpcServer(this IServiceCollection services)
    {
        services.AddGrpc(options =>
        {
            options.Interceptors.Add<EabpGrpcServerContextInterceptor>();
        });

        return services;
    }

    public static IHttpClientBuilder AddEabpGrpcClient<TClient>(
        this IServiceCollection services,
        string address)
        where TClient : class
    {
        return services
            .AddGrpcClient<TClient>(options => { options.Address = new Uri(address); })
            .ConfigurePrimaryHttpMessageHandler(() =>
                new GrpcWebHttp11Handler(new GrpcWebHandler(GrpcWebMode.GrpcWeb, new HttpClientHandler())))
            .AddInterceptor<EabpGrpcClientContextInterceptor>();
    }
}
