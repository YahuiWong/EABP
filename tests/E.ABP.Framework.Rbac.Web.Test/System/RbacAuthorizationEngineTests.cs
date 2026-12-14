using Shouldly;
using E.ABP.Framework.Rbac.Domain.Authorization.Engines;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class RbacAuthorizationEngineTests
{
    [Fact]
    public void NativeEngine_Should_Support_Wildcard_Grant()
    {
        var engine = new NativeRbacAuthorizationEngine();

        engine.IsGranted("system:menu:add", ["system:menu:*"]).ShouldBeTrue();
        engine.IsGranted("system:user:list", ["*:*:*"]).ShouldBeTrue();
        engine.IsGranted("system:menu:add", ["system:menu:query"]).ShouldBeFalse();
    }

    [Fact]
    public void CasbinEngine_Should_Support_Wildcard_Grant()
    {
        var engine = new CasbinRbacAuthorizationEngine();

        engine.IsGranted("system:menu:add", ["system:menu:*"]).ShouldBeTrue();
        engine.IsGranted("system:user:list", ["*:*:*"]).ShouldBeTrue();
        engine.IsGranted("system:menu:add", ["system:menu:query"]).ShouldBeFalse();
    }
}
