namespace E.ABP.Cli.Cli;

public static class CliParser
{
    private static readonly HashSet<string> ValidProfiles = new(StringComparer.OrdinalIgnoreCase)
    {
        "core",
        "enterprise"
    };

    private static readonly HashSet<string> ValidDbProviders = new(StringComparer.OrdinalIgnoreCase)
    {
        "sqlite",
        "mysql",
        "sqlserver",
        "pgsql"
    };

    private static readonly HashSet<string> ValidUiProviders = new(StringComparer.OrdinalIgnoreCase)
    {
        "none",
        "vue"
    };

    private static readonly HashSet<string> ValidCacheProviders = new(StringComparer.OrdinalIgnoreCase)
    {
        "memory",
        "redis"
    };

    private static readonly HashSet<string> ValidJobsProviders = new(StringComparer.OrdinalIgnoreCase)
    {
        "none",
        "hangfire"
    };

    public static bool TryParse(string[] args, out NewCommandOptions options, out string errorMessage)
    {
        options = new NewCommandOptions();
        errorMessage = string.Empty;

        if (args.Length < 2)
        {
            errorMessage = "Invalid command. Expected: eabp-cli new <ProjectName> [options].";
            return false;
        }

        if (!string.Equals(args[0], "new", StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = $"Unsupported command '{args[0]}'. Only 'new' is supported.";
            return false;
        }

        var projectName = args[1].Trim();
        if (string.IsNullOrWhiteSpace(projectName))
        {
            errorMessage = "ProjectName cannot be empty.";
            return false;
        }

        string profile = "core";
        string dbProvider = "sqlite";
        string uiProvider = "none";
        string cacheProvider = "memory";
        string jobsProvider = "none";
        string outputDirectory = Directory.GetCurrentDirectory();
        bool skipVerify = false;
        var modules = new List<string>();

        for (var i = 2; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                errorMessage = $"Unexpected token '{arg}'. Options must start with '--'.";
                return false;
            }

            var key = arg[2..];
            if (string.Equals(key, "skip-verify", StringComparison.OrdinalIgnoreCase))
            {
                skipVerify = true;
                continue;
            }

            if (i + 1 >= args.Length)
            {
                errorMessage = $"Missing value for option '--{key}'.";
                return false;
            }

            var value = args[++i].Trim();
            if (string.IsNullOrWhiteSpace(value))
            {
                errorMessage = $"Option '--{key}' cannot be empty.";
                return false;
            }

            switch (key.ToLowerInvariant())
            {
                case "profile":
                    if (!ValidProfiles.Contains(value))
                    {
                        errorMessage = $"Invalid profile '{value}'. Valid values: core, enterprise.";
                        return false;
                    }

                    profile = value.ToLowerInvariant();
                    break;
                case "modules":
                    modules.AddRange(ParseModules(value));
                    break;
                case "db":
                    if (!ValidDbProviders.Contains(value))
                    {
                        errorMessage = $"Invalid db provider '{value}'. Valid values: sqlite, mysql, sqlserver, pgsql.";
                        return false;
                    }

                    dbProvider = value.ToLowerInvariant();
                    break;
                case "ui":
                    if (!ValidUiProviders.Contains(value))
                    {
                        errorMessage = $"Invalid ui provider '{value}'. Valid values: none, vue.";
                        return false;
                    }

                    uiProvider = value.ToLowerInvariant();
                    break;
                case "cache":
                    if (!ValidCacheProviders.Contains(value))
                    {
                        errorMessage = $"Invalid cache provider '{value}'. Valid values: memory, redis.";
                        return false;
                    }

                    cacheProvider = value.ToLowerInvariant();
                    break;
                case "jobs":
                    if (!ValidJobsProviders.Contains(value))
                    {
                        errorMessage = $"Invalid jobs provider '{value}'. Valid values: none, hangfire.";
                        return false;
                    }

                    jobsProvider = value.ToLowerInvariant();
                    break;
                case "output":
                    outputDirectory = value;
                    break;
                default:
                    errorMessage = $"Unknown option '--{key}'.";
                    return false;
            }
        }

        options = new NewCommandOptions
        {
            ProjectName = projectName,
            Profile = profile,
            Modules = modules,
            DbProvider = dbProvider,
            UiProvider = uiProvider,
            CacheProvider = cacheProvider,
            JobsProvider = jobsProvider,
            OutputDirectory = outputDirectory,
            SkipVerify = skipVerify
        };

        return true;
    }

    public static string GetUsage()
    {
        return """
               Usage:
                 eabp-cli new <ProjectName> [options]
                 eabp-cli upgrade <ProjectPath> [options]
                 eabp-cli add-module <ModuleName> [options]

               Options:
                 --profile core|enterprise
                 --modules rbac,tenant,setting,feature,audit,cms
                 --db sqlite|mysql|sqlserver|pgsql
                 --ui none|vue
                 --cache redis|memory
                 --jobs hangfire|none
                 --output <directory>
                 --skip-verify
               """;
    }

    private static IEnumerable<string> ParseModules(string value)
    {
        return value
            .Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(x => x.ToLowerInvariant());
    }
}
