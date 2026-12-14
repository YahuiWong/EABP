namespace E.ABP.Cli.Cli;

public sealed class UpgradeCommandOptions
{
    public string ProjectPath { get; init; } = Directory.GetCurrentDirectory();

    public string TargetTemplateVersion { get; init; } = "v1";

    public bool DryRun { get; init; }
}
