using NetArchTest.Rules;
using Shouldly;
using E.ABP.Framework.Rbac.Application;
using E.ABP.Framework.Rbac.Application.Contracts;
using E.ABP.Framework.Rbac.Domain;

namespace E.ABP.Framework.Architecture.Test;

public class RbacLayerDependencyTests
{
    [Fact]
    public void Contracts_ShouldNotDependOn_Application_Or_Domain()
    {
        var result = Types.InAssembly(typeof(EABPFrameworkRbacApplicationContractsModule).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "E.ABP.Framework.Rbac.Application.Services",
                "E.ABP.Framework.Rbac.Web",
                "E.ABP.Framework.Rbac.SqlSugarCore")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(BuildFailureMessage(result));
    }

    [Fact]
    public void Domain_ShouldNotDependOn_Application_Layers()
    {
        var result = Types.InAssembly(typeof(EABPFrameworkRbacDomainModule).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "E.ABP.Framework.Rbac.Application.Services",
                "E.ABP.Framework.Rbac.Application.Contracts")
            .GetResult();

        result.IsSuccessful.ShouldBeTrue(BuildFailureMessage(result));
    }

    [Fact]
    public void Application_ShouldNotDependOn_Web_Or_OtherModulesDomain()
    {
        var result = Types.InAssembly(typeof(EABPFrameworkRbacApplicationModule).Assembly)
            .ShouldNot()
            .HaveDependencyOnAny(
                "E.ABP.Framework.Rbac.Web",
                "E.ABP.Modules.Admin",
                "E.ABP.Modules.AdminManagement",
                "E.ABP.Modules.TenantManagement.Domain",
                "E.ABP.Modules.SettingManagement.Domain")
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
