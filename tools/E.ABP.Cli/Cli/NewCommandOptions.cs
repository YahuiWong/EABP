namespace E.ABP.Cli.Cli;

public sealed class NewCommandOptions
{
    public string ProjectName { get; init; } = string.Empty;

    public string Profile { get; init; } = "core";

    public IReadOnlyList<string> Modules { get; init; } = Array.Empty<string>();

    public string DbProvider { get; init; } = "sqlite";

    public string UiProvider { get; init; } = "none";

    public string CacheProvider { get; init; } = "memory";

    public string JobsProvider { get; init; } = "none";

    public string OutputDirectory { get; init; } = Directory.GetCurrentDirectory();

    public bool SkipVerify { get; init; }
}
