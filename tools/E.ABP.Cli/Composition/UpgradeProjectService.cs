using System.Text.Json;
using System.Text.Json.Nodes;
using E.ABP.Cli.Cli;

namespace E.ABP.Cli.Composition;

public sealed class UpgradeProjectService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    public async Task<string> ExecuteAsync(UpgradeCommandOptions options)
    {
        var projectRootPath = Path.GetFullPath(options.ProjectPath);
        var manifestPath = Path.Combine(projectRootPath, "docs", "module-manifest.json");
        if (!File.Exists(manifestPath))
        {
            throw new InvalidOperationException($"Cannot find module manifest: {manifestPath}");
        }

        var manifestNode = JsonNode.Parse(await File.ReadAllTextAsync(manifestPath))
                           ?? throw new InvalidOperationException("Invalid module manifest content.");

        var modules = manifestNode["modules"]?.AsArray().Select(x => x?.GetValue<string>() ?? string.Empty)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToArray() ?? Array.Empty<string>();
        var oldVersion = manifestNode["templateVersion"]?.GetValue<string>() ?? "unknown";

        if (!options.DryRun)
        {
            manifestNode["templateVersion"] = options.TargetTemplateVersion;
            manifestNode["upgradedAtUtc"] = DateTime.UtcNow;
            await File.WriteAllTextAsync(manifestPath, manifestNode.ToJsonString(JsonOptions));
        }

        var reportPath = Path.Combine(projectRootPath, "docs", "upgrade-report.json");
        var report = new
        {
            upgradedAtUtc = DateTime.UtcNow,
            projectRoot = projectRootPath,
            oldTemplateVersion = oldVersion,
            targetTemplateVersion = options.TargetTemplateVersion,
            dryRun = options.DryRun,
            modules
        };
        await File.WriteAllTextAsync(reportPath, JsonSerializer.Serialize(report, JsonOptions));

        return reportPath;
    }
}
