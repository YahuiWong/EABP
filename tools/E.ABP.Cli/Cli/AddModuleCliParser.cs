namespace E.ABP.Cli.Cli;

public static class AddModuleCliParser
{
    private static readonly HashSet<string> ValidTemplates = new(StringComparer.OrdinalIgnoreCase)
    {
        "cms"
    };

    public static bool TryParse(string[] args, out AddModuleCommandOptions options, out string errorMessage)
    {
        options = new AddModuleCommandOptions();
        errorMessage = string.Empty;

        if (args.Length < 2)
        {
            errorMessage = "Invalid command. Expected: eabp-cli add-module <ModuleName> [options].";
            return false;
        }

        if (!string.Equals(args[0], "add-module", StringComparison.OrdinalIgnoreCase))
        {
            errorMessage = $"Unsupported command '{args[0]}'. Only 'add-module' is supported.";
            return false;
        }

        var moduleName = args[1].Trim();
        if (string.IsNullOrWhiteSpace(moduleName))
        {
            errorMessage = "ModuleName cannot be empty.";
            return false;
        }

        var template = "cms";
        var namespaceRoot = "E.ABP.Modules";
        var outputDirectory = Directory.GetCurrentDirectory();
        string? moduleFolder = null;
        string? displayName = null;
        var routePrefix = "api/app";
        string? serviceName = null;
        var webPort = 19020;
        var dbMigratorPort = 19021;
        var withWeb = true;
        var withDbMigrator = true;
        var addToSolution = true;
        string? solutionPath = null;
        var skipVerify = false;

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
                case "template":
                    if (!ValidTemplates.Contains(value))
                    {
                        errorMessage = "Invalid template '" + value + "'. Valid values: cms.";
                        return false;
                    }

                    template = value.ToLowerInvariant();
                    break;
                case "namespace":
                    namespaceRoot = value;
                    break;
                case "output":
                    outputDirectory = value;
                    break;
                case "module-folder":
                    moduleFolder = value;
                    break;
                case "display-name":
                    displayName = value;
                    break;
                case "route-prefix":
                    routePrefix = value;
                    break;
                case "service-name":
                    serviceName = value;
                    break;
                case "web-port":
                    if (!int.TryParse(value, out webPort) || webPort <= 0)
                    {
                        errorMessage = $"Invalid web port '{value}'.";
                        return false;
                    }

                    break;
                case "dbmigrator-port":
                    if (!int.TryParse(value, out dbMigratorPort) || dbMigratorPort <= 0)
                    {
                        errorMessage = $"Invalid dbmigrator port '{value}'.";
                        return false;
                    }

                    break;
                case "with-web":
                    if (!TryParseBool(value, out withWeb))
                    {
                        errorMessage = $"Invalid boolean value for --with-web: '{value}'.";
                        return false;
                    }

                    break;
                case "with-dbmigrator":
                    if (!TryParseBool(value, out withDbMigrator))
                    {
                        errorMessage = $"Invalid boolean value for --with-dbmigrator: '{value}'.";
                        return false;
                    }

                    break;
                case "add-to-solution":
                    if (!TryParseBool(value, out addToSolution))
                    {
                        errorMessage = $"Invalid boolean value for --add-to-solution: '{value}'.";
                        return false;
                    }

                    break;
                case "solution":
                    solutionPath = value;
                    break;
                default:
                    errorMessage = $"Unknown option '--{key}'.";
                    return false;
            }
        }

        options = new AddModuleCommandOptions
        {
            ModuleName = moduleName,
            Template = template,
            NamespaceRoot = namespaceRoot,
            OutputDirectory = outputDirectory,
            ModuleFolder = moduleFolder,
            DisplayName = displayName,
            RoutePrefix = routePrefix,
            ServiceName = serviceName,
            WebPort = webPort,
            DbMigratorPort = dbMigratorPort,
            WithWeb = withWeb,
            WithDbMigrator = withDbMigrator,
            AddToSolution = addToSolution,
            SolutionPath = solutionPath,
            SkipVerify = skipVerify
        };

        return true;
    }

    public static string GetUsage()
    {
        return """
               Usage:
                 eabp-cli add-module <ModuleName> [options]

               Options:
                 --template cms
                 --namespace <root-namespace>
                 --output <directory>
                 --module-folder <kebab-folder>
                 --display-name <text>
                 --route-prefix <api-prefix>
                 --service-name <service-name>
                 --web-port <port>
                 --dbmigrator-port <port>
                 --with-web true|false
                 --with-dbmigrator true|false
                 --add-to-solution true|false
                 --solution <path-to-slnx-or-sln>
                 --skip-verify
               """;
    }

    private static bool TryParseBool(string value, out bool parsed)
    {
        if (bool.TryParse(value, out parsed))
        {
            return true;
        }

        switch (value.Trim().ToLowerInvariant())
        {
            case "1":
            case "y":
            case "yes":
            case "on":
                parsed = true;
                return true;
            case "0":
            case "n":
            case "no":
            case "off":
                parsed = false;
                return true;
            default:
                parsed = false;
                return false;
        }
    }
}
