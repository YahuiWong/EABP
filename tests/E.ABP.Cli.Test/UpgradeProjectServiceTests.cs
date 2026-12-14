using System.Text.Json;
using E.ABP.Cli.Cli;
using E.ABP.Cli.Composition;
using Shouldly;

namespace E.ABP.Cli.Test;

public class UpgradeProjectServiceTests
{
    [Fact]
    public async Task ExecuteAsync_Should_Update_TemplateVersion_And_Write_Report()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "eabp-cli-upgrade-test", Guid.NewGuid().ToString("N"));
        var docsPath = Path.Combine(tempRoot, "docs");
        Directory.CreateDirectory(docsPath);

        try
        {
            var manifestPath = Path.Combine(docsPath, "module-manifest.json");
            await File.WriteAllTextAsync(manifestPath, """
                                                     {
                                                       "projectName": "DemoApp",
                                                       "profile": "enterprise",
                                                       "modules": ["rbac", "tenant", "notification"],
                                                       "templateVersion": "v1"
                                                     }
                                                     """);

            var service = new UpgradeProjectService();
            var reportPath = await service.ExecuteAsync(new UpgradeCommandOptions
            {
                ProjectPath = tempRoot,
                TargetTemplateVersion = "v2"
            });

            File.Exists(reportPath).ShouldBeTrue();

            using var manifestDoc = JsonDocument.Parse(await File.ReadAllTextAsync(manifestPath));
            manifestDoc.RootElement.GetProperty("templateVersion").GetString().ShouldBe("v2");

            using var reportDoc = JsonDocument.Parse(await File.ReadAllTextAsync(reportPath));
            reportDoc.RootElement.GetProperty("targetTemplateVersion").GetString().ShouldBe("v2");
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
    public async Task ExecuteAsync_DryRun_Should_Not_Modify_Manifest()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "eabp-cli-upgrade-test", Guid.NewGuid().ToString("N"));
        var docsPath = Path.Combine(tempRoot, "docs");
        Directory.CreateDirectory(docsPath);

        try
        {
            var manifestPath = Path.Combine(docsPath, "module-manifest.json");
            await File.WriteAllTextAsync(manifestPath, """
                                                     {
                                                       "projectName": "DemoApp",
                                                       "profile": "core",
                                                       "modules": ["rbac"],
                                                       "templateVersion": "v1"
                                                     }
                                                     """);

            var service = new UpgradeProjectService();
            await service.ExecuteAsync(new UpgradeCommandOptions
            {
                ProjectPath = tempRoot,
                TargetTemplateVersion = "v3",
                DryRun = true
            });

            using var manifestDoc = JsonDocument.Parse(await File.ReadAllTextAsync(manifestPath));
            manifestDoc.RootElement.GetProperty("templateVersion").GetString().ShouldBe("v1");
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, true);
            }
        }
    }
}
