namespace E.ABP.Cli.Composition;

public sealed record AddModuleResult(
    string ModuleName,
    string ModuleFolder,
    string OutputRoot,
    string? SolutionPath,
    IReadOnlyList<string> GeneratedProjectPaths);
