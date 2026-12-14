using E.ABP.Cli.Cli;
using E.ABP.Cli.Composition;
using Shouldly;

namespace E.ABP.Cli.Test;

public class AddModuleServiceTests
{
    [Fact]
    public async Task ExecuteAsync_Should_Generate_Management_Module_From_Template()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "eabp-cli-add-module-test", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);

        try
        {
            CreateTemplateFile(
                tempRoot,
                "module/cms-management/E.ABP.Modules.CmsManagement.Domain/E.ABP.Modules.CmsManagement.Domain.csproj",
                "<Project><PropertyGroup><RootNamespace>E.ABP.Modules.CmsManagement.Domain</RootNamespace></PropertyGroup></Project>");

            CreateTemplateFile(
                tempRoot,
                "module/cms-management/E.ABP.Modules.CmsManagement.Application/Services/CmsManagementService.cs",
                "namespace E.ABP.Modules.CmsManagement.Application; public class CmsManagementService { public string Name => \"cmsManagement\"; }");

            var service = new AddModuleService();
            var options = new AddModuleCommandOptions
            {
                ModuleName = "Blog",
                Template = "cms",
                NamespaceRoot = "Acme.Modules",
                OutputDirectory = tempRoot,
                TemplateRootDirectory = Path.Combine(tempRoot, "module"),
                WithWeb = false,
                WithDbMigrator = false,
                AddToSolution = false,
                SkipVerify = true
            };

            var result = await service.ExecuteAsync(options);

            result.ModuleName.ShouldBe("Blog");
            result.ModuleFolder.ShouldBe("blog");
            result.GeneratedProjectPaths.Count.ShouldBe(1);

            var generatedCsproj = result.GeneratedProjectPaths.Single();
            File.Exists(generatedCsproj).ShouldBeTrue();
            File.ReadAllText(generatedCsproj).ShouldContain("Acme.Modules.BlogManagement.Domain");

            var generatedService = Directory.GetFiles(
                    Path.Combine(tempRoot, "module", "blog-management"),
                    "BlogManagementService.cs",
                    SearchOption.AllDirectories)
                .Single();
            File.Exists(generatedService).ShouldBeTrue();
            var serviceCode = File.ReadAllText(generatedService);
            serviceCode.ShouldContain("namespace Acme.Modules.BlogManagement.Application");
            serviceCode.ShouldContain("blogManagement");
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, true);
            }
        }
    }

    [Fact]
    public async Task ExecuteAsync_Should_Generate_Web_And_DbMigrator_When_Enabled()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "eabp-cli-add-module-test", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);

        try
        {
            CreateTemplateFile(
                tempRoot,
                "module/cms-management/E.ABP.Modules.CmsManagement.Domain/E.ABP.Modules.CmsManagement.Domain.csproj",
                "<Project><PropertyGroup><RootNamespace>E.ABP.Modules.CmsManagement.Domain</RootNamespace></PropertyGroup></Project>");

            CreateTemplateFile(
                tempRoot,
                "module/cms/E.ABP.Modules.Cms.Web/E.ABP.Modules.Cms.Web.csproj",
                "<Project><PropertyGroup><AssemblyName>E.ABP.Modules.Cms.Web</AssemblyName></PropertyGroup></Project>");
            CreateTemplateFile(
                tempRoot,
                "module/cms/E.ABP.Modules.Cms.Web/appsettings.json",
                "{\"App\":{\"SelfUrl\":\"http://*:19002\"},\"DbConnOptions\":{\"ServiceName\":\"cms\"}}\n");

            CreateTemplateFile(
                tempRoot,
                "module/cms/E.ABP.Modules.Cms.DbMigrator.Host/E.ABP.Modules.Cms.DbMigrator.Host.csproj",
                "<Project><PropertyGroup><AssemblyName>E.ABP.Modules.Cms.DbMigrator.Host</AssemblyName></PropertyGroup></Project>");
            CreateTemplateFile(
                tempRoot,
                "module/cms/E.ABP.Modules.Cms.DbMigrator.Host/appsettings.json",
                "{\"App\":{\"SelfUrl\":\"http://*:19004\"},\"DbConnOptions\":{\"ServiceName\":\"cms\"}}\n");

            var service = new AddModuleService();
            var options = new AddModuleCommandOptions
            {
                ModuleName = "KnowledgeBase",
                Template = "cms",
                OutputDirectory = tempRoot,
                TemplateRootDirectory = Path.Combine(tempRoot, "module"),
                NamespaceRoot = "E.ABP.Modules",
                ServiceName = "kb",
                WithWeb = true,
                WithDbMigrator = true,
                AddToSolution = false,
                SkipVerify = true,
                WebPort = 19200,
                DbMigratorPort = 19201
            };

            var result = await service.ExecuteAsync(options);

            result.GeneratedProjectPaths.Count.ShouldBe(3);

            var webAppSettings = Path.Combine(tempRoot, "module", "knowledge-base", "E.ABP.Modules.KnowledgeBase.Web", "appsettings.json");
            File.Exists(webAppSettings).ShouldBeTrue();
            var webJson = File.ReadAllText(webAppSettings);
            webJson.ShouldContain("http://*:19200");
            webJson.ShouldContain("\"ServiceName\":\"kb\"");

            var dbMigratorAppSettings = Path.Combine(tempRoot, "module", "knowledge-base", "E.ABP.Modules.KnowledgeBase.DbMigrator.Host", "appsettings.json");
            File.Exists(dbMigratorAppSettings).ShouldBeTrue();
            var dbJson = File.ReadAllText(dbMigratorAppSettings);
            dbJson.ShouldContain("http://*:19201");
            dbJson.ShouldContain("\"ServiceName\":\"kb\"");
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, true);
            }
        }
    }

    private static void CreateTemplateFile(string root, string relativePath, string content)
    {
        var fullPath = Path.Combine(root, relativePath);
        var directory = Path.GetDirectoryName(fullPath);
        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        File.WriteAllText(fullPath, content);
    }
}
