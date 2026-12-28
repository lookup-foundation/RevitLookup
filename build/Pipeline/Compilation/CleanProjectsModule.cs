using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using Sourcy.DotNet;

namespace Build.Pipeline.Compilation;

/// <summary>
///     Represents the pipeline step that cleans the build output of the projects and the output directory of the pipeline.
/// </summary>
/// <param name="buildOptions">The options that locate the output directory.</param>
[SkipIf<OnCI>]
public sealed class CleanProjectsModule(IOptions<BuildOptions> buildOptions) : Module
{
    /// <inheritdoc />
    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var repository = await context.Tools.Git.Information.GetRequiredInfoAsync(cancellationToken);
        var outputDirectory = repository.Root.GetFolder(buildOptions.Value.OutputDirectory);
        var buildOutputDirectories = repository.Root
            .GetFolders(folder => folder.Name is "bin" or "obj")
            .Where(folder => folder.Parent != Projects.Build.Directory);

        foreach (var buildOutputDirectory in buildOutputDirectories)
        {
            buildOutputDirectory.Clean();
        }

        if (outputDirectory.Exists)
        {
            outputDirectory.Clean();
        }
    }
}
