using E.ABP.Cli.Cli;
using E.ABP.Cli.Composition;

if (args.Length == 0)
{
    Console.Error.WriteLine("Invalid command.");
    Console.Error.WriteLine();
    Console.Error.WriteLine(CliParser.GetUsage());
    Console.Error.WriteLine();
    Console.Error.WriteLine(UpgradeCliParser.GetUsage());
    Console.Error.WriteLine();
    Console.Error.WriteLine(AddModuleCliParser.GetUsage());
    return 1;
}

var command = args[0].ToLowerInvariant();
switch (command)
{
    case "upgrade":
    {
        if (!UpgradeCliParser.TryParse(args, out var upgradeOptions, out var errorMessage))
        {
            Console.Error.WriteLine(errorMessage);
            Console.Error.WriteLine();
            Console.Error.WriteLine(CliParser.GetUsage());
            Console.Error.WriteLine();
            Console.Error.WriteLine(UpgradeCliParser.GetUsage());
            return 1;
        }

        try
        {
            var service = new UpgradeProjectService();
            var reportPath = await service.ExecuteAsync(upgradeOptions);
            Console.WriteLine($"Project upgraded at '{upgradeOptions.ProjectPath}'.");
            Console.WriteLine($"Upgrade report: {reportPath}");
            if (upgradeOptions.DryRun)
            {
                Console.WriteLine("Dry run mode enabled, manifest file unchanged.");
            }

            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Upgrade failed: {ex.Message}");
            return 2;
        }
    }
    case "new":
    {
        if (!CliParser.TryParse(args, out var options, out var errorMessage))
        {
            Console.Error.WriteLine(errorMessage);
            Console.Error.WriteLine();
            Console.Error.WriteLine(CliParser.GetUsage());
            Console.Error.WriteLine();
            Console.Error.WriteLine(UpgradeCliParser.GetUsage());
            return 1;
        }

        var service = new NewProjectService(
            new ModuleCompositionResolver(),
            new CompositionArtifactsWriter(),
            new SmokeCommandRunner());

        try
        {
            await service.ExecuteAsync(options);
            Console.WriteLine($"Project '{options.ProjectName}' generated at '{Path.GetFullPath(Path.Combine(options.OutputDirectory, options.ProjectName))}'.");
            if (options.SkipVerify)
            {
                Console.WriteLine("Smoke verification skipped (--skip-verify).");
            }
            else
            {
                Console.WriteLine("Smoke verification passed: dotnet restore/build/test (Category=Smoke).");
            }

            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Generation failed: {ex.Message}");
            return 2;
        }
    }
    case "add-module":
    {
        if (!AddModuleCliParser.TryParse(args, out var options, out var errorMessage))
        {
            Console.Error.WriteLine(errorMessage);
            Console.Error.WriteLine();
            Console.Error.WriteLine(AddModuleCliParser.GetUsage());
            return 1;
        }

        try
        {
            var service = new AddModuleService();
            var result = await service.ExecuteAsync(options);
            Console.WriteLine($"Module '{result.ModuleName}' generated under '{Path.Combine(result.OutputRoot, "module")}'.");
            Console.WriteLine($"Generated projects: {result.GeneratedProjectPaths.Count}");
            if (!string.IsNullOrWhiteSpace(result.SolutionPath))
            {
                Console.WriteLine($"Added to solution: {result.SolutionPath}");
            }

            if (options.SkipVerify)
            {
                Console.WriteLine("Verification skipped (--skip-verify).");
            }
            else
            {
                Console.WriteLine("Verification passed: dotnet build (generated projects).");
            }

            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Add module failed: {ex.Message}");
            return 2;
        }
    }
    default:
        Console.Error.WriteLine($"Unsupported command '{args[0]}'.");
        Console.Error.WriteLine();
        Console.Error.WriteLine(CliParser.GetUsage());
        Console.Error.WriteLine();
        Console.Error.WriteLine(UpgradeCliParser.GetUsage());
        Console.Error.WriteLine();
        Console.Error.WriteLine(AddModuleCliParser.GetUsage());
        return 1;
}
