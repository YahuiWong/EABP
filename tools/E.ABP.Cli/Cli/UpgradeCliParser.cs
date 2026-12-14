namespace E.ABP.Cli.Cli;

public static class UpgradeCliParser
{
    public static bool TryParse(string[] args, out UpgradeCommandOptions options, out string errorMessage)
    {
        options = new UpgradeCommandOptions();
        errorMessage = string.Empty;

        if (args.Length < 2)
        {
            errorMessage = "Invalid command. Expected: eabp-cli upgrade <ProjectPath> [options].";
            return false;
        }

        if (!string.Equals(args[0], "upgrade", StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = $"Unsupported command '{args[0]}'. Only 'upgrade' is supported.";
            return false;
        }

        var projectPath = args[1].Trim();
        if (string.IsNullOrWhiteSpace(projectPath))
        {
            errorMessage = "ProjectPath cannot be empty.";
            return false;
        }

        var targetTemplateVersion = "v1";
        var dryRun = false;

        for (var i = 2; i < args.Length; i++)
        {
            var arg = args[i];
            if (!arg.StartsWith("--", StringComparison.Ordinal))
            {
                errorMessage = $"Unexpected token '{arg}'. Options must start with '--'.";
                return false;
            }

            var key = arg[2..];
            if (string.Equals(key, "dry-run", StringComparison.OrdinalIgnoreCase))
            {
                dryRun = true;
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
                case "template-version":
                    targetTemplateVersion = value;
                    break;
                default:
                    errorMessage = $"Unknown option '--{key}'.";
                    return false;
            }
        }

        options = new UpgradeCommandOptions
        {
            ProjectPath = projectPath,
            TargetTemplateVersion = targetTemplateVersion,
            DryRun = dryRun
        };

        return true;
    }

    public static string GetUsage()
    {
        return """
               Usage:
                 eabp-cli upgrade <ProjectPath> [options]

               Options:
                 --template-version <version>
                 --dry-run
               """;
    }
}
