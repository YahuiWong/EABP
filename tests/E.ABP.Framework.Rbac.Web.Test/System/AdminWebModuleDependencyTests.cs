using E.ABP.Modules.Admin.Web;
using Shouldly;
using Volo.Abp.Modularity;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class AdminWebModuleDependencyTests
{
    [Fact]
    public void AdminWebModule_Should_Not_Depend_On_RbacApplicationModule()
    {
        var dependsOnAttribute = typeof(EABPModulesAdminWebModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), true)
            .OfType<DependsOnAttribute>()
            .Single();

        var dependencyNames = dependsOnAttribute.DependedTypes
            .Select(x => x.FullName)
            .ToHashSet(StringComparer.Ordinal);

        dependencyNames.ShouldNotContain("E.ABP.Framework.Rbac.Application.EABPFrameworkRbacApplicationModule");
        dependencyNames.ShouldContain("E.ABP.Modules.AccountManagement.Application.EABPModulesAccountManagementApplicationModule");
        dependencyNames.ShouldContain("E.ABP.Modules.AdminManagement.Application.EABPModulesAdminManagementApplicationModule");
        dependencyNames.ShouldContain("E.ABP.Modules.IdentityManagement.SqlSugarCore.EABPModulesIdentityManagementSqlSugarCoreModule");
        dependencyNames.ShouldNotContain("E.ABP.Framework.Rbac.SqlSugarCore.EABPFrameworkRbacSqlSugarCoreModule");
    }
}
