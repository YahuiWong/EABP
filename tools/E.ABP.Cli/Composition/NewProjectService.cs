using E.ABP.Cli.Cli;

namespace E.ABP.Cli.Composition;

public sealed class NewProjectService
{
    private readonly ModuleCompositionResolver _compositionResolver;
    private readonly CompositionArtifactsWriter _artifactsWriter;
    private readonly SmokeCommandRunner _smokeCommandRunner;

    public NewProjectService(
        ModuleCompositionResolver compositionResolver,
        CompositionArtifactsWriter artifactsWriter,
        SmokeCommandRunner smokeCommandRunner)
    {
        _compositionResolver = compositionResolver;
        _artifactsWriter = artifactsWriter;
        _smokeCommandRunner = smokeCommandRunner;
    }

    public async Task ExecuteAsync(NewCommandOptions options)
    {
        var composition = _compositionResolver.Resolve(options);
        var projectRootPath = Path.GetFullPath(Path.Combine(options.OutputDirectory, options.ProjectName));

        await _artifactsWriter.WriteAsync(projectRootPath, options, composition);

        if (!options.SkipVerify)
        {
            await _smokeCommandRunner.ExecuteAsync(projectRootPath, options.ProjectName);
        }
    }
}
