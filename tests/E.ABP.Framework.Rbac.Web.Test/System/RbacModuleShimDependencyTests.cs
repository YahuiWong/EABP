using E.ABP.Framework.Rbac.Domain;
using E.ABP.Framework.Rbac.SqlSugarCore;
using Shouldly;
using Volo.Abp.Modularity;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class RbacModuleShimDependencyTests
{
    [Fact]
    public void RbacDomainModule_Should_Depend_On_IdentityManagementDomainModule()
    {
        var dependsOnAttribute = typeof(EABPFrameworkRbacDomainModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), true)
            .OfType<DependsOnAttribute>()
            .Single();

        var dependencyNames = dependsOnAttribute.DependedTypes
            .Select(x => x.FullName)
            .ToHashSet(StringComparer.Ordinal);

        dependencyNames.ShouldContain("E.ABP.Modules.IdentityManagement.Domain.EABPModulesIdentityManagementDomainModule");
    }

    [Fact]
    public void RbacSqlSugarCoreModule_Should_Depend_On_IdentityManagementSqlSugarCoreModule()
    {
        var dependsOnAttribute = typeof(EABPFrameworkRbacSqlSugarCoreModule)
            .GetCustomAttributes(typeof(DependsOnAttribute), true)
            .OfType<DependsOnAttribute>()
            .Single();

        var dependencyNames = dependsOnAttribute.DependedTypes
            .Select(x => x.FullName)
            .ToHashSet(StringComparer.Ordinal);

        dependencyNames.ShouldContain("E.ABP.Modules.IdentityManagement.SqlSugarCore.EABPModulesIdentityManagementSqlSugarCoreModule");
    }
}
