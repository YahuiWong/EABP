using E.ABP.Cli.Cli;

namespace E.ABP.Cli.Composition;

public sealed class ModuleCompositionResolver
{
    private static readonly string[] CoreProfileModules =
    {
        "rbac",
        "tenant",
        "setting",
        "feature",
        "audit"
    };

    private static readonly string[] EnterpriseProfileModules =
    {
        "rbac",
        "tenant",
        "setting",
        "email",
        "feature",
        "audit",
        "file",
        "language",
        "notification",
        "cms"
    };

    private static readonly string[] ModuleOrder =
    {
        "rbac",
        "tenant",
        "setting",
        "email",
        "feature",
        "audit",
        "file",
        "language",
        "notification",
        "cms"
    };

    private static readonly HashSet<string> SupportedModules = new(ModuleOrder, StringComparer.OrdinalIgnoreCase);

    private static readonly Dictionary<string, string[]> ModuleDependencies = new(StringComparer.OrdinalIgnoreCase)
    {
        ["setting"] = new[] { "tenant" },
        ["email"] = new[] { "setting" }
    };

    public ResolvedComposition Resolve(NewCommandOptions options)
    {
        var selected = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var module in GetProfileDefaults(options.Profile))
        {
            selected.Add(module);
        }

        foreach (var module in options.Modules)
        {
            if (string.Equals(module, "core", StringComparison.OrdinalIgnoreCase))
            {
                foreach (var coreModule in CoreProfileModules)
                {
                    selected.Add(coreModule);
                }

                continue;
            }

            if (!SupportedModules.Contains(module))
            {
                throw new InvalidOperationException($"Unknown module '{module}'.");
            }

            selected.Add(module);
        }

        ApplyDependencyRules(selected);

        var orderedModules = ModuleOrder.Where(selected.Contains).ToList();
        var dependencies = orderedModules.ToDictionary(
            module => module,
            module => (IReadOnlyList<string>)(ModuleDependencies.TryGetValue(module, out var requires)
                ? requires.Where(selected.Contains).ToList()
                : Array.Empty<string>()),
            StringComparer.OrdinalIgnoreCase);

        return new ResolvedComposition(options.Profile, orderedModules, dependencies);
    }

    private static IEnumerable<string> GetProfileDefaults(string profile)
    {
        return profile.Equals("enterprise", StringComparison.OrdinalIgnoreCase)
            ? EnterpriseProfileModules
            : CoreProfileModules;
    }

    private static void ApplyDependencyRules(HashSet<string> selected)
    {
        bool changed;
        do
        {
            changed = false;
            foreach (var module in selected.ToList())
            {
                if (!ModuleDependencies.TryGetValue(module, out var requires))
                {
                    continue;
                }

                foreach (var dependency in requires)
                {
                    if (selected.Add(dependency))
                    {
                        changed = true;
                    }
                }
            }
        } while (changed);
    }
}
