using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Shouldly;
using E.ABP.Framework.Rbac.Domain.Authorization.Engines;
using E.ABP.Framework.Rbac.Domain.Shared.Options;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class RbacAuthorizationEngineResolverTests
{
    [Fact]
    public void Resolver_Should_Return_Configured_Casbin_Engine()
    {
        var resolver = BuildResolver(RbacAuthorizationEngineNames.Casbin);

        resolver.Resolve().Name.ShouldBe(RbacAuthorizationEngineNames.Casbin);
    }

    [Fact]
    public void Resolver_Should_Fallback_To_Native_If_Configured_Engine_Missing()
    {
        var resolver = BuildResolver("UnknownEngine");

        resolver.Resolve().Name.ShouldBe(RbacAuthorizationEngineNames.Native);
    }

    private static RbacAuthorizationEngineResolver BuildResolver(string engineName)
    {
        var engines = new IRbacAuthorizationEngine[]
        {
            new NativeRbacAuthorizationEngine(),
            new CasbinRbacAuthorizationEngine(new PermissionCodeRbacAuthorizationPolicyStore())
        };

        return new RbacAuthorizationEngineResolver(
            engines,
            Options.Create(new RbacAuthorizationOptions
            {
                Engine = engineName
            }),
            NullLogger<RbacAuthorizationEngineResolver>.Instance);
    }
}
