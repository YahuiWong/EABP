namespace E.ABP.Cli.Cli;

public sealed class AddModuleCommandOptions
{
    public string ModuleName { get; init; } = string.Empty;

    public string Template { get; init; } = "cms";

    public string NamespaceRoot { get; init; } = "E.ABP.Modules";

    public string OutputDirectory { get; init; } = Directory.GetCurrentDirectory();

    public string? ModuleFolder { get; init; }

    public string? DisplayName { get; init; }

    public string RoutePrefix { get; init; } = "api/app";

    public string? ServiceName { get; init; }

    public int WebPort { get; init; } = 19020;

    public int DbMigratorPort { get; init; } = 19021;

    public bool WithWeb { get; init; } = true;

    public bool WithDbMigrator { get; init; } = true;

    public bool AddToSolution { get; init; } = true;

    public string? SolutionPath { get; init; }

    public bool SkipVerify { get; init; }

    // Internal/testing override. Defaults to <OutputDirectory>/module.
    public string? TemplateRootDirectory { get; init; }
}
