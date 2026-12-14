using System.Diagnostics;

namespace E.ABP.Cli.Composition;

public sealed class SmokeCommandRunner
{
    public async Task ExecuteAsync(string projectRootPath, string projectName)
    {
        var solutionFileName = $"{projectName}.sln";
        var solutionXFileName = $"{projectName}.slnx";
        var hostProject = Path.Combine("src", $"{projectName}.Host", $"{projectName}.Host.csproj");
        var smokeTestProject = Path.Combine("tests", $"{projectName}.SmokeTests", $"{projectName}.SmokeTests.csproj");

        await RunAsync(projectRootPath, "dotnet", "new", "sln", "-n", projectName);
        await RunAsync(projectRootPath, "dotnet", "sln", solutionFileName, "add", hostProject);
        await RunAsync(projectRootPath, "dotnet", "sln", solutionFileName, "add", smokeTestProject);
        await RunAsync(projectRootPath, "dotnet", "solution", "migrate", solutionFileName);
        File.Delete(Path.Combine(projectRootPath, solutionFileName));

        await RunAsync(projectRootPath, "dotnet", "restore");
        await RunAsync(projectRootPath, "dotnet", "build", solutionXFileName, "--no-restore");
        await RunAsync(projectRootPath, "dotnet", "test", solutionXFileName, "--no-build", "--filter", "Category=Smoke");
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
            throw new InvalidOperationException($"Command failed ({process.ExitCode}): {fileName} {string.Join(' ', arguments)}{Environment.NewLine}{stdout}{Environment.NewLine}{stderr}");
        }
    }
}
