using Shouldly;
using Xunit;
using Yarp.ReverseProxy.Configuration;

namespace E.ABP.Framework.Rbac.Test.System;

public class GatewayHostSmokeContractTests : GatewayWebHostSmokeTestBase
{
    [Fact]
    public void Gateway_Host_Should_Load_Key_Routes_And_Clusters()
    {
        var proxyConfig = GetRequiredService<IProxyConfigProvider>().GetConfig();
        var routes = proxyConfig.Routes.ToDictionary(route => route.RouteId, StringComparer.Ordinal);
        var clusters = proxyConfig.Clusters.ToDictionary(cluster => cluster.ClusterId, StringComparer.Ordinal);

        routes.ShouldContainKey("admin_app_compat");
        routes.ShouldContainKey("admin_api");
        routes.ShouldContainKey("cms_api");
        routes.ShouldContainKey("cms_site");
        routes.ShouldContainKey("chat_management_api");
        routes.ShouldContainKey("gdpr_api");

        routes["admin_app_compat"].ClusterId.ShouldBe("admin_cluster");
        routes["admin_app_compat"].Match.Path.ShouldBe("/api/app/{**catch-all}");
        routes["chat_management_api"].ClusterId.ShouldBe("chat_cluster");
        routes["chat_management_api"].Match.Path.ShouldBe("/api/app/chat-management/{*catch-all}");
        routes["cms_site"].ClusterId.ShouldBe("cms_site_cluster");
        routes["cms_site"].Match.Path.ShouldBe("/site/{**catch-all}");

        clusters.ShouldContainKey("admin_cluster");
        clusters.ShouldContainKey("cms_cluster");
        clusters.ShouldContainKey("cms_site_cluster");
        clusters.ShouldContainKey("chat_cluster");

        clusters["admin_cluster"].Destinations.ShouldNotBeNull();
        clusters["admin_cluster"].Destinations!.Single().Value.Address.ShouldBe("http://localhost:19001");
        clusters["cms_cluster"].Destinations!.Single().Value.Address.ShouldBe("http://localhost:19002");
        clusters["cms_site_cluster"].Destinations!.Single().Value.Address.ShouldBe("http://localhost:19005");
        clusters["chat_cluster"].Destinations!.Single().Value.Address.ShouldBe("http://localhost:19007");
    }

    [Fact]
    public void Gateway_Host_Should_Preserve_Key_Transform_Contracts()
    {
        var proxyConfig = GetRequiredService<IProxyConfigProvider>().GetConfig();
        var routes = proxyConfig.Routes.ToDictionary(route => route.RouteId, StringComparer.Ordinal);

        HasTransform(routes["admin_api"], "PathRemovePrefix", "/api/admin").ShouldBeTrue();
        HasTransform(routes["cms_api"], "PathRemovePrefix", "/api/cms").ShouldBeTrue();
        HasTransform(routes["cms_site"], "PathRemovePrefix", "/site").ShouldBeTrue();
        HasTransform(routes["cms_site"], "RequestHeader", "X-Forwarded-Prefix").ShouldBeTrue();
    }

    private static bool HasTransform(RouteConfig route, string key, string value)
    {
        return route.Transforms?.Any(transform =>
            transform.TryGetValue(key, out var actualValue)
            && string.Equals(actualValue, value, StringComparison.Ordinal)) == true;
    }
}
