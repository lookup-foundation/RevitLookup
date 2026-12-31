using Build.Pipeline.Testing;
using Build.Pipeline.Versioning;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.FileSystem;
using Sourcy.DotNet;

namespace Build.Pipeline.Compilation.Executables;

/// <summary>
///     Represents the pipeline step that publishes the window, the command line, its launcher, the updater, and the custom actions of the installers with Native AOT for Windows x64.
/// </summary>
/// <remarks>The step publishes the projects one after another, because the window, the command line, and the updater compile the contracts.</remarks>
[DependsOn<CompileProjectsModule>]
[DependsOn<TestProjectsModule>(Optional = true)]
[DependsOn<ResolveVersioningModule>]
public sealed class PublishNativeExecutablesModule : Module<PublishNativeExecutablesResult>
{
    /// <inheritdoc />
    protected override async Task<PublishNativeExecutablesResult> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var versioningResult = await context.GetModule<ResolveVersioningModule>();
        var versioning = versioningResult.Value;

        return new PublishNativeExecutablesResult
        {
            Desktop = await PublishAsync(context, new FilePath(Projects.RevitLookup_Desktop.FullName), versioning, cancellationToken),
            Cli = await PublishAsync(context, new FilePath(Projects.RevitLookup_Cli.FullName), versioning, cancellationToken),
            Launcher = await PublishAsync(context, new FilePath(Projects.RevitLookup_Launcher.FullName), versioning, cancellationToken),
            Updater = await PublishAsync(context, new FilePath(Projects.Installer_Updater.FullName), versioning, cancellationToken),
            CustomActions = await PublishAsync(context, new FilePath(Projects.Installer_Msi_CustomActions.FullName), versioning, cancellationToken)
        };
    }

    /// <summary>
    ///     Publishes the specified project to the <c>bin/native</c> folder of the project.
    /// </summary>
    private static async Task<FolderPath> PublishAsync(IModuleContext context, FilePath project, ResolveVersioningResult versioning, CancellationToken cancellationToken)
    {
        var outputDirectory = project.Folder!
            .GetFolder("bin")
            .GetFolder("native");

        if (outputDirectory.Exists)
        {
            outputDirectory.Clean();
        }

        await context.RunSubModuleAsync(project.NameWithoutExtension, token => context.Tools.DotNet.PublishAsync(CreateOptions(project, outputDirectory, versioning), cancellationToken: token), cancellationToken);

        return outputDirectory;
    }

    /// <summary>
    ///     Creates the options of the command that publishes an executable of a release.
    /// </summary>
    private static DotNetPublishOptions CreateOptions(FilePath project, FolderPath outputDirectory, ResolveVersioningResult versioning)
    {
        return new DotNetPublishOptions
        {
            ProjectSolution = project.Path,
            Configuration = "Release",
            Runtime = "win-x64",
            Output = outputDirectory.Path,
            Properties =
            [
                ("Environment", "Production"),
                ("Version", versioning.Version)
            ]
        };
    }
}
