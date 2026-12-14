using Shouldly;
using E.ABP.Framework.Rbac.Domain.Authorization.Engines;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class RbacAuthorizationPolicyStoreTests
{
    [Fact]
    public void PermissionCodePolicyStore_Should_Convert_Wildcard_And_ResourceAction()
    {
        var store = new PermissionCodeRbacAuthorizationPolicyStore();

        var policies = store.BuildPolicies("current", ["system:menu:*", "*", "system:user:list"]);

        policies.Count.ShouldBe(3);
        policies[0].ShouldBe(new RbacAuthorizationPolicy("current", "system:menu", "*"));
        policies[1].ShouldBe(new RbacAuthorizationPolicy("current", "*", "*"));
        policies[2].ShouldBe(new RbacAuthorizationPolicy("current", "system:user", "list"));
    }
}
