using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class LegacyRbacContractNamespaceSurfaceGuardTests
{
    private const string LegacyDtoNamespaceToken = "E.ABP.Framework.Rbac.Application.Contracts.Dtos";
    private const string LegacyServiceContractNamespaceToken = "E.ABP.Framework.Rbac.Application.Contracts.IServices";
    private const string LegacyApplicationServicesNamespaceDeclaration = "namespace E.ABP.Framework.Rbac.Application.Services";

    private static readonly string[] LegacyDtoReferenceAllowedPrefixes =
    {
        "module/account-management/E.ABP.Modules.AccountManagement.Application/Services/",
        "module/identity-management/E.ABP.Modules.IdentityManagement.Application.Contracts/Dtos/",
        "module/identity-management/E.ABP.Modules.IdentityManagement.Application.Contracts/IServices/",
        "module/identity-management/E.ABP.Modules.IdentityManagement.Application/Services/",
    };

    private static readonly string[] LegacyDtoReferenceAllowedFiles =
    {
        "module/identity-management/E.ABP.Modules.IdentityManagement.Application/EABPFrameworkRbacApplicationModule.cs",
        "tests/E.ABP.Framework.Architecture.Test/RoleManagementContractTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/AccountFrameworkRbacTest.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/AuditLogCompatibilityMapperTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/ClaimTypeCrudCompatibilityTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/ClaimTypeHttpJsonContractTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/ConfigCrudCompatibilityTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/ConfigSettingCompatibilityMapperTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/LdapAdAuthenticationServiceTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/LdapAdDirectorySearchServiceTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/LoginLogPersistenceTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/MenuAndRoleHttpJsonContractTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/OrgCrudCompatibilityTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/OrganizationUnitCrudCompatibilityTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/OrganizationUnitMemberManagementTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/OrganizationUnitRoleManagementTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/UserFrameworkRbacTest.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/UserHttpJsonContractTests.cs",
    };

    private static readonly string[] LegacyServiceContractAllowedPrefixes =
    {
        "module/account-management/E.ABP.Modules.AccountManagement.Application/Services/",
        "module/identity-management/E.ABP.Modules.IdentityManagement.Application.Contracts/IServices/",
        "module/identity-management/E.ABP.Modules.IdentityManagement.Application/Services/",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/",
    };

    private static readonly string[] LegacyServiceContractAllowedFiles =
    {
        "module/admin/E.ABP.Modules.Admin.Web/Compatibility/LegacyMenuServiceAdapter.cs",
        "module/admin/E.ABP.Modules.Admin.Web/EABPModulesAdminWebModule.cs",
        "module/identity-management/E.ABP.Modules.IdentityManagement.Application/EABPFrameworkRbacApplicationModule.cs",
        "tests/E.ABP.Framework.Architecture.Test/RoleManagementContractTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/EABPFrameworkRbacTestModule.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/AccountFrameworkRbacTest.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/ClaimTypeCrudCompatibilityTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/ConfigCrudCompatibilityTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/LegacyRbacContractNamespaceSurfaceGuardTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/LoginLogPersistenceTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/MenuLegacyContractCompatibilityTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/MenuLegacySurfaceGuardTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/OrgCrudCompatibilityTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/OrganizationUnitCrudCompatibilityTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/OrganizationUnitMemberManagementTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/OrganizationUnitRoleManagementTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/RbacResourceDefinitionTests.cs",
        "tests/E.ABP.Framework.Rbac.Web.Test/System/UserFrameworkRbacTest.cs",
    };

    [Fact]
    public void Legacy_Dto_Namespace_References_Should_Stay_Within_Allowlisted_Source_Files()
    {
        var matches = FindSourceFilesContaining(LegacyDtoNamespaceToken);

        matches.ShouldSatisfyAllConditions(
            paths => paths.ShouldNotBeEmpty(),
            paths => paths.ShouldAllBe(path => IsAllowedPath(path, LegacyDtoReferenceAllowedPrefixes, LegacyDtoReferenceAllowedFiles))
        );
    }

    [Fact]
    public void Legacy_Service_Contract_Namespace_References_Should_Stay_Within_Allowlisted_Source_Files()
    {
        var matches = FindSourceFilesContaining(LegacyServiceContractNamespaceToken);

        matches.ShouldSatisfyAllConditions(
            paths => paths.ShouldNotBeEmpty(),
            paths => paths.ShouldAllBe(path => IsAllowedPath(path, LegacyServiceContractAllowedPrefixes, LegacyServiceContractAllowedFiles))
        );
    }

    [Fact]
    public void Legacy_Application_Service_Namespace_Declarations_Should_Stay_Within_Identity_Application_Service_Files()
    {
        var matches = FindSourceFilesContaining(LegacyApplicationServicesNamespaceDeclaration);

        matches.ShouldSatisfyAllConditions(
            paths => paths.ShouldNotBeEmpty(),
            paths => paths.ShouldAllBe(path =>
                path.StartsWith(
                    "module/identity-management/E.ABP.Modules.IdentityManagement.Application/Services/",
                    StringComparison.Ordinal))
        );
    }

    private static bool IsAllowedPath(string path, string[] allowedPrefixes, string[] allowedFiles)
    {
        return allowedFiles.Contains(path, StringComparer.Ordinal) ||
               allowedPrefixes.Any(prefix => path.StartsWith(prefix, StringComparison.Ordinal));
    }

    private static string[] FindSourceFilesContaining(string token)
    {
        var root = FindRepositoryRoot();
        var candidateRoots = new[]
        {
            Path.Combine(root, "module"),
            Path.Combine(root, "tests")
        };

        return candidateRoots
            .Where(Directory.Exists)
            .SelectMany(directory => Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories))
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(path => !path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(path => !path.EndsWith($"{Path.DirectorySeparatorChar}LegacyRbacContractNamespaceSurfaceGuardTests.cs", StringComparison.Ordinal))
            .Where(path => File.ReadAllText(path).Contains(token, StringComparison.Ordinal))
            .Select(path => Path.GetRelativePath(root, path).Replace('\\', '/'))
            .OrderBy(path => path, StringComparer.Ordinal)
            .ToArray();
    }

    private static string FindRepositoryRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);

        while (current is not null)
        {
            // 用仓库根必然存在且稳定的标志物定位。
            // 这里曾用 .para 作为标志之一，但 .para 已迁出到独立的知识库，
            // 继续依赖它会让本测试在正常检出的仓库里直接找不到根目录。
            var solutionPath = Path.Combine(current.FullName, "E.ABP.slnx");
            var modulePath = Path.Combine(current.FullName, "module");
            var testsPath = Path.Combine(current.FullName, "tests");

            if (File.Exists(solutionPath) &&
                Directory.Exists(modulePath) &&
                Directory.Exists(testsPath))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new DirectoryNotFoundException("Repository root not found from test base directory.");
    }
}
