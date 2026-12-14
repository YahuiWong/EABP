namespace E.ABP.Cli.Composition;

public sealed record ResolvedComposition(
    string Profile,
    IReadOnlyList<string> Modules,
    IReadOnlyDictionary<string, IReadOnlyList<string>> Dependencies);
