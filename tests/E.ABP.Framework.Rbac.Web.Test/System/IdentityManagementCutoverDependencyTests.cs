using E.ABP.Modules.AccountManagement.Application;
using E.ABP.Modules.Admin.Domain.Shared;
using E.ABP.Modules.AdminManagement.Application;
using E.ABP.Modules.AdminManagement.Application.Contracts;
using E.ABP.Modules.AdminManagement.SqlSugarCore;
using E.ABP.Modules.IdentityManagement.Domain;
using Shouldly;
using Volo.Abp.Modularity;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class IdentityManagementCutoverDependencyTests
{
    [Fact]
    public void AccountManagementApplication_Should_Depend_On_IdentityDomain_Not_RbacDomain()
    {
        var dependencyNames = GetDependencyNames(typeof(EABPModulesAccountManagementApplicationModule));

        dependencyNames.ShouldContain("E.ABP.Modules.IdentityManagement.Domain.EABPModulesIdentityManagementDomainModule");
        dependencyNames.ShouldNotContain("E.ABP.Framework.Rbac.Domain.EABPFrameworkRbacDomainModule");
    }

    [Fact]
    public void AdminManagementApplication_Should_Depend_On_IdentityDomain_Not_RbacDomain()
    {
        var dependencyNames = GetDependencyNames(typeof(EABPModulesAdminManagementApplicationModule));

        dependencyNames.ShouldContain("E.ABP.Modules.IdentityManagement.Domain.EABPModulesIdentityManagementDomainModule");
        dependencyNames.ShouldNotContain("E.ABP.Framework.Rbac.Domain.EABPFrameworkRbacDomainModule");
    }

    [Fact]
    public void AdminManagementSqlSugarCore_Should_Depend_On_IdentityDomain_Not_RbacDomain()
    {
        var dependencyNames = GetDependencyNames(typeof(EABPModulesAdminManagementSqlSugarCoreModule));

        dependencyNames.ShouldContain("E.ABP.Modules.IdentityManagement.Domain.EABPModulesIdentityManagementDomainModule");
        dependencyNames.ShouldNotContain("E.ABP.Framework.Rbac.Domain.EABPFrameworkRbacDomainModule");
    }

    [Fact]
    public void IdentityDomain_Should_Depend_On_IdentityDomainShared_Not_RbacDomainShared()
    {
        var dependencyNames = GetDependencyNames(typeof(EABPModulesIdentityManagementDomainModule));

        dependencyNames.ShouldContain("E.ABP.Modules.IdentityManagement.Domain.Shared.EABPModulesIdentityManagementDomainSharedModule");
        dependencyNames.ShouldNotContain("E.ABP.Framework.Rbac.Domain.Shared.EABPFrameworkRbacDomainSharedModule");
    }

    [Fact]
    public void AdminDomainShared_Should_Depend_On_IdentityDomainShared_Not_RbacDomainShared()
    {
        var dependencyNames = GetDependencyNames(typeof(EABPModulesAdminDomainSharedModule));

        dependencyNames.ShouldContain("E.ABP.Modules.IdentityManagement.Domain.Shared.EABPModulesIdentityManagementDomainSharedModule");
        dependencyNames.ShouldNotContain("E.ABP.Framework.Rbac.Domain.Shared.EABPFrameworkRbacDomainSharedModule");
    }

    [Fact]
    public void AdminManagementContracts_Should_Depend_On_IdentityDomainShared_Not_RbacDomainShared()
    {
        var dependencyNames = GetDependencyNames(typeof(EABPModulesAdminManagementApplicationContractsModule));

        dependencyNames.ShouldContain("E.ABP.Modules.IdentityManagement.Domain.Shared.EABPModulesIdentityManagementDomainSharedModule");
        dependencyNames.ShouldNotContain("E.ABP.Framework.Rbac.Domain.Shared.EABPFrameworkRbacDomainSharedModule");
    }

    private static HashSet<string?> GetDependencyNames(Type moduleType)
    {
        var dependsOnAttribute = moduleType
            .GetCustomAttributes(typeof(DependsOnAttribute), true)
            .OfType<DependsOnAttribute>()
            .Single();

        return dependsOnAttribute.DependedTypes
            .Select(x => x.FullName)
            .ToHashSet(StringComparer.Ordinal);
    }
}
