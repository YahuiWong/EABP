using System.Text.Json;
using E.ABP.Cli.Cli;
using E.ABP.Cli.Composition;
using Shouldly;

namespace E.ABP.Cli.Test;

public class NewProjectServiceTests
{
    [Fact]
    public async Task ExecuteAsync_Should_Generate_Manifest_And_AppSettings()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "eabp-cli-test", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);

        try
        {
            var service = new NewProjectService(
                new ModuleCompositionResolver(),
                new CompositionArtifactsWriter(),
                new SmokeCommandRunner());

            var options = new NewCommandOptions
            {
                ProjectName = "DemoApp",
                Profile = "core",
                DbProvider = "sqlite",
                UiProvider = "vue",
                CacheProvider = "memory",
                JobsProvider = "none",
                OutputDirectory = tempRoot,
                SkipVerify = true
            };

            await service.ExecuteAsync(options);

            var projectRoot = Path.Combine(tempRoot, "DemoApp");
            var manifestPath = Path.Combine(projectRoot, "docs", "module-manifest.json");
            var modulePackagesPath = Path.Combine(projectRoot, "docs", "module-packages.json");
            var appsettingsPath = Path.Combine(projectRoot, "appsettings.generated.json");
            var hostProjectPath = Path.Combine(projectRoot, "src", "DemoApp.Host", "DemoApp.Host.csproj");

            File.Exists(manifestPath).ShouldBeTrue();
            File.Exists(modulePackagesPath).ShouldBeTrue();
            File.Exists(appsettingsPath).ShouldBeTrue();
            File.Exists(hostProjectPath).ShouldBeTrue();

            using var manifestDoc = JsonDocument.Parse(File.ReadAllText(manifestPath));
            var profile = manifestDoc.RootElement.GetProperty("profile").GetString();
            profile.ShouldBe("core");

            var modules = manifestDoc.RootElement.GetProperty("modules").EnumerateArray().Select(x => x.GetString()).ToArray();
            modules.ShouldContain("tenant");
            modules.ShouldContain("setting");

            var hostProjectContent = File.ReadAllText(hostProjectPath);
            hostProjectContent.ShouldContain("UseEabpModulePackages");
            hostProjectContent.ShouldContain("E.ABP.Modules.TenantManagement.Application");
            hostProjectContent.ShouldContain("E.ABP.Modules.SettingManagement.Application");

            using var appSettingsDoc = JsonDocument.Parse(File.ReadAllText(appsettingsPath));
            var dbProvider = appSettingsDoc.RootElement.GetProperty("Database").GetProperty("Provider").GetString();
            dbProvider.ShouldBe("sqlite");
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
