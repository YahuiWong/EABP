using NetArchTest.Rules;
using Shouldly;
using E.ABP.Modules.AdminManagement.Application;

namespace E.ABP.Framework.Architecture.Test;

public class AdminManagementLayerDependencyTests
{
    [Fact]
    public void Application_ShouldNotDependOn_Rbac_Application_Layers()
    {
        var result = Types.InAssembly(typeof(EABPModulesAdminManagementApplicationModule).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "E.ABP.Framework.Rbac.Application",
                "E.ABP.Framework.Rbac.Application.Contracts")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(BuildFailureMessage(result));
    }

    private static string BuildFailureMessage(TestResult result)
    {
        if (result.IsSuccessful)
        {
            return string.Empty;
        }

        var names = result.FailingTypeNames ?? Array.Empty<string>();
        return $"Architecture rule violated by: {string.Join(", ", names)}";
    }
}
