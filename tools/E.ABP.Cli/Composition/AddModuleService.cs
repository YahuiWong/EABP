using System.Diagnostics;
using System.Text.RegularExpressions;
using E.ABP.Cli.Cli;

namespace E.ABP.Cli.Composition;

public sealed class AddModuleService
{
    public async Task<AddModuleResult> ExecuteAsync(AddModuleCommandOptions options)
    {
        if (!string.Equals(options.Template, "cms", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException($"Unsupported template '{options.Template}'.");
        }

        var outputRoot = Path.GetFullPath(options.OutputDirectory);
        var moduleName = ToPascalCase(options.ModuleName);
        if (string.IsNullOrWhiteSpace(moduleName))
        {
            throw new InvalidOperationException("ModuleName is invalid after normalization.");
        }

        var namespaceRoot = string.IsNullOrWhiteSpace(options.NamespaceRoot)
            ? "E.ABP.Modules"
            : options.NamespaceRoot.Trim();

        var moduleFolder = string.IsNullOrWhiteSpace(options.ModuleFolder)
            ? ToKebabCase(moduleName)
            : ToKebabCase(options.ModuleFolder!);
        var routePrefix = string.IsNullOrWhiteSpace(options.RoutePrefix) ? "api/app" : options.RoutePrefix.Trim();
        var serviceName = string.IsNullOrWhiteSpace(options.ServiceName) ? moduleFolder : options.ServiceName.Trim();

        var templateRoot = string.IsNullOrWhiteSpace(options.TemplateRootDirectory)
            ? Path.Combine(Directory.GetCurrentDirectory(), "module")
            : Path.GetFullPath(options.TemplateRootDirectory!);

        var managementTemplatePath = Path.Combine(templateRoot, "cms-management");
        var serviceTemplatePath = Path.Combine(templateRoot, "cms");

        if (!Directory.Exists(managementTemplatePath))
        {
            throw new DirectoryNotFoundException($"Template folder not found: {managementTemplatePath}");
        }

        if ((options.WithWeb || options.WithDbMigrator) && !Directory.Exists(serviceTemplatePath))
        {
            throw new DirectoryNotFoundException($"Template folder not found: {serviceTemplatePath}");
        }

        var managementTargetPath = Path.Combine(outputRoot, "module", $"{moduleFolder}-management");
        EnsurePathNotExists(managementTargetPath);

        var serviceTargetPath = Path.Combine(outputRoot, "module", moduleFolder);
        if (options.WithWeb || options.WithDbMigrator)
        {
            EnsurePathNotExists(serviceTargetPath);
        }

        var replacements = BuildReplacements(moduleName, moduleFolder, namespaceRoot, routePrefix, serviceName, options.WebPort, options.DbMigratorPort);

        var generatedProjects = new List<string>();
        CopyDirectoryTree(managementTemplatePath, managementTargetPath, replacements, generatedProjects);

        if (options.WithWeb)
        {
            var webTemplatePath = Path.Combine(serviceTemplatePath, "E.ABP.Modules.Cms.Web");
            if (!Directory.Exists(webTemplatePath))
            {
                throw new DirectoryNotFoundException($"Template folder not found: {webTemplatePath}");
            }
        }

        if (options.WithDbMigrator)
        {
            var dbMigratorTemplatePath = Path.Combine(serviceTemplatePath, "E.ABP.Modules.Cms.DbMigrator.Host");
            if (!Directory.Exists(dbMigratorTemplatePath))
            {
                throw new DirectoryNotFoundException($"Template folder not found: {dbMigratorTemplatePath}");
            }
        }

        if (options.WithWeb || options.WithDbMigrator)
        {
            var includeProjectDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (options.WithWeb)
            {
                includeProjectDirectories.Add("E.ABP.Modules.Cms.Web");
            }

            if (options.WithDbMigrator)
            {
                includeProjectDirectories.Add("E.ABP.Modules.Cms.DbMigrator.Host");
            }

            CopyDirectoryTree(
                serviceTemplatePath,
                serviceTargetPath,
                replacements,
                generatedProjects,
                relativePath => includeProjectDirectories.Any(prefix =>
                    relativePath.Equals(prefix, StringComparison.OrdinalIgnoreCase)
                    || relativePath.StartsWith(prefix + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)
                    || relativePath.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase)));
        }

        string? solutionPath = null;
        if (options.AddToSolution)
        {
            solutionPath = ResolveSolutionPath(outputRoot, options.SolutionPath);
            foreach (var project in generatedProjects)
            {
                await RunAsync(outputRoot, "dotnet", "sln", solutionPath, "add", project);
            }
        }

        if (!options.SkipVerify)
        {
            foreach (var project in generatedProjects)
            {
                await RunAsync(outputRoot, "dotnet", "build", project);
            }
        }

        return new AddModuleResult(moduleName, moduleFolder, outputRoot, solutionPath, generatedProjects);
    }

    private static List<KeyValuePair<string, string>> BuildReplacements(
        string moduleName,
        string moduleFolder,
        string namespaceRoot,
        string routePrefix,
        string serviceName,
        int webPort,
        int dbMigratorPort)
    {
        var lowerCamelModuleName = char.ToLowerInvariant(moduleName[0]) + moduleName[1..];

        return new List<KeyValuePair<string, string>>
        {
            new("E.ABP.Modules.CmsManagement", $"{namespaceRoot}.{moduleName}Management"),
            new("E.ABP.Modules.Cms", $"{namespaceRoot}.{moduleName}"),
            new("EABPModulesCmsDbMigratorHost", $"EABPModules{moduleName}DbMigratorHost"),
            new("EABPModulesCmsManagement", $"EABPModules{moduleName}Management"),
            new("EABPModulesCmsWeb", $"EABPModules{moduleName}Web"),
            new("EABPModulesCms", $"EABPModules{moduleName}"),
            new("\"api/app\"", $"\"{routePrefix}\""),
            new("\"ServiceName\": \"cms\"", $"\"ServiceName\": \"{serviceName}\""),
            new("http://*:19002", $"http://*:{webPort}"),
            new("http://*:19004", $"http://*:{dbMigratorPort}"),
            new("EABP.Cms.Web", $"EABP.{moduleName}.Web"),
            new("EABP.Cms.DbMigrator.Host", $"EABP.{moduleName}.DbMigrator.Host"),
            new("eabp_cms_default", $"eabp_{moduleFolder}_default"),
            new("cms-dev.db", $"{moduleFolder}-dev.db"),
            new("\"ServiceName\":\"cms\"", $"\"ServiceName\":\"{serviceName}\""),
            new("cmsManagement", $"{lowerCamelModuleName}Management"),
            new("CmsManagement", $"{moduleName}Management"),
            new("Cms", moduleName),
            new("cms", moduleFolder)
        };
    }

    private static void CopyDirectoryTree(
        string sourceRoot,
        string targetRoot,
        IReadOnlyList<KeyValuePair<string, string>> replacements,
        ICollection<string> generatedProjects,
        Func<string, bool>? includeRelativePath = null)
    {
        Directory.CreateDirectory(targetRoot);

        foreach (var directory in Directory.GetDirectories(sourceRoot, "*", SearchOption.AllDirectories))
        {
            if (ShouldSkipPath(directory))
            {
                continue;
            }

            var relativePath = Path.GetRelativePath(sourceRoot, directory);
            if (includeRelativePath is not null && !includeRelativePath(relativePath))
            {
                continue;
            }

            var targetRelativePath = ApplyReplacements(relativePath, replacements);
            Directory.CreateDirectory(Path.Combine(targetRoot, targetRelativePath));
        }

        foreach (var file in Directory.GetFiles(sourceRoot, "*", SearchOption.AllDirectories))
        {
            if (ShouldSkipPath(file))
            {
                continue;
            }

            var relativePath = Path.GetRelativePath(sourceRoot, file);
            if (includeRelativePath is not null && !includeRelativePath(relativePath))
            {
                continue;
            }

            var targetRelativePath = ApplyReplacements(relativePath, replacements);
            var targetFilePath = Path.Combine(targetRoot, targetRelativePath);
            var targetFileDirectory = Path.GetDirectoryName(targetFilePath);
            if (!string.IsNullOrWhiteSpace(targetFileDirectory))
            {
                Directory.CreateDirectory(targetFileDirectory);
            }

            var content = File.ReadAllText(file);
            content = ApplyReplacements(content, replacements);
            File.WriteAllText(targetFilePath, content);

            if (targetFilePath.EndsWith(".csproj", StringComparison.OrdinalIgnoreCase))
            {
                generatedProjects.Add(targetFilePath);
            }
        }
    }

    private static bool ShouldSkipPath(string path)
    {
        var normalized = path.Replace('\\', '/');
        if (normalized.Contains("/bin/", StringComparison.OrdinalIgnoreCase)
            || normalized.Contains("/obj/", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        var fileName = Path.GetFileName(normalized);
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        return fileName.EndsWith(".db", StringComparison.OrdinalIgnoreCase)
               || fileName.EndsWith(".db-wal", StringComparison.OrdinalIgnoreCase)
               || fileName.EndsWith(".db-shm", StringComparison.OrdinalIgnoreCase);
    }

    private static string ApplyReplacements(string value, IReadOnlyList<KeyValuePair<string, string>> replacements)
    {
        if (string.IsNullOrEmpty(value) || replacements.Count == 0)
        {
            return value;
        }

        var staged = value;
        var placeholders = new Dictionary<string, string>(replacements.Count, StringComparer.Ordinal);
        for (var i = 0; i < replacements.Count; i++)
        {
            var key = replacements[i].Key;
            if (string.IsNullOrEmpty(key))
            {
                continue;
            }

            var placeholder = $"__EABPCLI_REP_{i}__";
            staged = staged.Replace(key, placeholder, StringComparison.Ordinal);
            placeholders[placeholder] = replacements[i].Value;
        }

        foreach (var placeholder in placeholders)
        {
            staged = staged.Replace(placeholder.Key, placeholder.Value, StringComparison.Ordinal);
        }

        return staged;
    }

    private static void EnsurePathNotExists(string path)
    {
        if (Directory.Exists(path) || File.Exists(path))
        {
            throw new InvalidOperationException($"Target path already exists: {path}");
        }
    }

    private static string ResolveSolutionPath(string outputRoot, string? explicitSolutionPath)
    {
        if (!string.IsNullOrWhiteSpace(explicitSolutionPath))
        {
            var fullPath = Path.GetFullPath(explicitSolutionPath!);
            if (!File.Exists(fullPath))
            {
                throw new FileNotFoundException($"Solution file not found: {fullPath}");
            }

            return fullPath;
        }

        var defaultSlnx = Path.Combine(outputRoot, "E.ABP.slnx");
        if (File.Exists(defaultSlnx))
        {
            return defaultSlnx;
        }

        var candidates = Directory.GetFiles(outputRoot, "*.slnx")
            .Concat(Directory.GetFiles(outputRoot, "*.sln"))
            .ToArray();

        if (candidates.Length == 1)
        {
            return candidates[0];
        }

        if (candidates.Length == 0)
        {
            throw new InvalidOperationException("No solution file found. Use --solution or --add-to-solution false.");
        }

        throw new InvalidOperationException("Multiple solution files found. Use --solution to specify one.");
    }

    private static async Task RunAsync(string workingDirectory, string fileName, params string[] arguments)
    {
        using var process = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = fileName,
                WorkingDirectory = workingDirectory,
                RedirectStandardError = true,
                RedirectStandardOutput = true,
                UseShellExecute = false
            }
        };

        foreach (var arg in arguments)
        {
            process.StartInfo.ArgumentList.Add(arg);
        }

        if (!process.Start())
        {
            throw new InvalidOperationException($"Failed to start command: {fileName} {string.Join(' ', arguments)}");
        }

        var stdoutTask = process.StandardOutput.ReadToEndAsync();
        var stderrTask = process.StandardError.ReadToEndAsync();

        await process.WaitForExitAsync();
        var stdout = await stdoutTask;
        var stderr = await stderrTask;

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"Command failed ({process.ExitCode}): {fileName} {string.Join(' ', arguments)}{Environment.NewLine}{stdout}{Environment.NewLine}{stderr}");
        }
    }

    private static string ToPascalCase(string value)
    {
        var normalized = value.Trim();
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return string.Empty;
        }

        var parts = Regex.Split(normalized, "[^A-Za-z0-9]+")
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToArray();

        if (parts.Length == 0)
        {
            return string.Empty;
        }

        var result = string.Concat(parts.Select(ToPascalPart));
        if (char.IsDigit(result[0]))
        {
            result = "M" + result;
        }

        return result;
    }

    private static string ToKebabCase(string value)
    {
        var normalized = ToPascalCase(value);
        if (string.IsNullOrWhiteSpace(normalized))
        {
            return "module";
        }

        var chars = new List<char>(normalized.Length + 8);
        for (var i = 0; i < normalized.Length; i++)
        {
            var ch = normalized[i];
            if (char.IsUpper(ch) && i > 0)
            {
                chars.Add('-');
            }

            chars.Add(char.ToLowerInvariant(ch));
        }

        return new string(chars.ToArray());
    }

    private static string ToPascalPart(string part)
    {
        if (part.Length == 1)
        {
            return part.ToUpperInvariant();
        }

        return char.ToUpperInvariant(part[0]) + part[1..];
    }
}
