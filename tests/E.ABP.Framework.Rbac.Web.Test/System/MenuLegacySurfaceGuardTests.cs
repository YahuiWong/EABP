using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class MenuLegacySurfaceGuardTests
{
    private static readonly string LegacyMenuServiceTypeToken = string.Concat(
        "E.ABP.Framework.Rbac.Application.Contracts.IServices",
        ".IMenuService");

    private static readonly string LegacyMenuServiceDeclarationToken = string.Concat(
        "public interface IMenuService : ",
        "E.ABP.Modules.AdminManagement.Application.Contracts.IServices.IMenuService");

    private static readonly string LegacyMenuAdapterToken = string.Concat(
        "Legacy",
        "MenuServiceAdapter");

    [Fact]
    public void Legacy_Menu_Service_Type_Reference_Should_Stay_Within_Allowlisted_Source_Files()
    {
        var matches = FindSourceFilesContaining(LegacyMenuServiceTypeToken);

        matches.ShouldBe(new[]
        {
            "module/admin/E.ABP.Modules.Admin.Web/Compatibility/LegacyMenuServiceAdapter.cs",
            "module/admin/E.ABP.Modules.Admin.Web/EABPModulesAdminWebModule.cs",
            "tests/E.ABP.Framework.Rbac.Web.Test/System/MenuLegacyContractCompatibilityTests.cs"
        }, ignoreOrder: true);
    }

    [Fact]
    public void Legacy_Menu_Service_Declaration_Should_Stay_In_Identity_Compatibility_Contract_File()
    {
        var matches = FindSourceFilesContaining(LegacyMenuServiceDeclarationToken);

        matches.ShouldBe(new[]
        {
            "module/identity-management/E.ABP.Modules.IdentityManagement.Application.Contracts/IServices/IMenuService.cs"
        }, ignoreOrder: true);
    }

    [Fact]
    public void Legacy_Menu_Adapter_Should_Stay_Within_Allowlisted_Source_Files()
    {
        var matches = FindSourceFilesContaining(LegacyMenuAdapterToken);

        matches.ShouldBe(new[]
        {
            "module/admin/E.ABP.Modules.Admin.Web/Compatibility/LegacyMenuServiceAdapter.cs",
            "module/admin/E.ABP.Modules.Admin.Web/EABPModulesAdminWebModule.cs",
            "tests/E.ABP.Framework.Rbac.Web.Test/EABPFrameworkRbacTestModule.cs",
            "tests/E.ABP.Framework.Rbac.Web.Test/System/LegacyRbacContractNamespaceSurfaceGuardTests.cs"
        }, ignoreOrder: true);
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
            .Where(path => !path.EndsWith($"{Path.DirectorySeparatorChar}MenuLegacySurfaceGuardTests.cs", StringComparison.Ordinal))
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
