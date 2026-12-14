using E.ABP.Framework.Rbac.Web;
using Shouldly;
using Volo.Abp.Modularity;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class WebModuleDependencyTests
{
    [Fact]
    public void WebModule_Should_Be_Compatibility_Wrapper_Over_AdminWebModule()
    {
        var dependsOnAttribute = typeof(EABPFrameworkRbacWebModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), true)
            .OfType<DependsOnAttribute>()
            .Single();

        var dependencyNames = dependsOnAttribute.DependedTypes
            .Select(x => x.FullName)
            .ToHashSet(StringComparer.Ordinal);

        dependencyNames.ShouldContain("E.ABP.Modules.Admin.Web.EABPModulesAdminWebModule");
    }
}
