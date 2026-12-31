using Build.Pipeline.Compilation.Executables;
using Build.Pipeline.Versioning;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.FileSystem;
using Sourcy.DotNet;

namespace Build.Pipeline.Compilation.Revit;

/// <summary>
///     Represents the pipeline step that publishes the add-in for each supported version of Revit.
/// </summary>
/// <remarks>
///     The add-in publishes without the window, and the packages take the window from <see cref="PublishNativeExecutablesModule" />.
///     The step starts after this module, because both compile the contracts.
/// </remarks>
[DependsOn<PublishNativeExecutablesModule>]
[DependsOn<ResolveVersioningModule>]
public sealed class PublishAddinModule : Module<PublishedAddin[]>
{
    /// <summary>
    ///     The target of the add-in in the solution, the solution folder and the name of the project.
    /// </summary>
    private const string AddinTarget = @"Revit\RevitLookup";

    /// <inheritdoc />
    protected override async Task<PublishedAddin[]> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var versioningResult = await context.GetModule<ResolveVersioningModule>();
        var project = new FilePath(Projects.RevitLookup.FullName);
        var publishedAddins = new List<PublishedAddin>();

        foreach (var addin in versioningResult.Value.Addins)
        {
            var publishDirectory = project.Folder!
                .GetFolder("bin")
                .GetFolder(addin.Configuration)
                .GetFolder("publish");

            if (publishDirectory.Exists)
            {
                publishDirectory.Clean();
            }

            await context.RunSubModuleAsync(addin.Configuration, token => context.Tools.DotNet.BuildAsync(CreateOptions(addin), cancellationToken: token), cancellationToken);

            publishedAddins.Add(new PublishedAddin(addin, publishDirectory));
        }

        return [.. publishedAddins];
    }

    /// <summary>
    ///     Creates the options of the command that publishes the add-in of a release in the specified configuration.
    /// </summary>
    /// <remarks>
    ///     <para>The command builds the target of the add-in in the solution. The solution selects the <c>Release</c> configuration for the contracts.</para>
    ///     <para>A continuous integration build replaces the local paths of the sources in the symbols. The NuGet package of the descriptors contains these symbols.</para>
    /// </remarks>
    private static DotNetBuildOptions CreateOptions(AddinVersion addin)
    {
        return new DotNetBuildOptions
        {
            ProjectSolution = Solutions.RevitLookup.FullName,
            Configuration = addin.Configuration,
            Arguments = [$"-t:{AddinTarget}"],
            Properties =
            [
                ("Environment", "Production"),
                ("PublishAddin", "true"),
                ("DeployAddin", "false"),
                ("BuildExecutables", "false"),
                ("IncludeExecutables", "false"),
                ("ContinuousIntegrationBuild", "true"),
                ("Version", addin.Version)
            ]
        };
    }
}
