using Build.Pipeline.Packaging.NuGet;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.FileSystem;
using ModularPipelines.Options;
using Sourcy.DotNet;

namespace Build.Pipeline.Testing;

/// <summary>
///     Represents the pipeline step that compiles the sample add-in with the created NuGet packages.
/// </summary>
[DependsOn<PackNuGetPackageModule>]
public sealed class TestNuGetPackageModule : Module
{
    /// <summary>
    ///     The environment variable that contains the path to the folder with the packages.
    /// </summary>
    private const string PackagesVariable = "REVITLOOKUP_TEST_PACKAGES";

    private static readonly string[] Configurations = ["Release.R21", "Release.R27"];

    /// <inheritdoc />
    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var packagesResult = await context.GetModule<PackNuGetPackageModule>();
        var packagesFolder = packagesResult.Value[0].Folder!;

        // NuGet never replaces a restored package that has the same version
        var restoreFolder = FolderPath.CreateTemporaryFolder();
        try
        {
            foreach (var configuration in Configurations)
            {
                await context.RunSubModuleAsync(configuration, token => CompileSampleAsync(context, configuration, packagesFolder, restoreFolder, token), cancellationToken);
            }
        }
        finally
        {
            restoreFolder.Delete();
        }
    }

    private static async Task CompileSampleAsync(IModuleContext context, string configuration, FolderPath packagesFolder, FolderPath restoreFolder, CancellationToken cancellationToken)
    {
        var userPackagesPath = Environment.GetEnvironmentVariable("NUGET_PACKAGES") ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".nuget", "packages");

        await context.Tools.DotNet.BuildAsync(new DotNetBuildOptions
        {
            ProjectSolution = Projects.RevitLookup_Descriptors_Sample.FullName,
            Configuration = configuration,
            DisableBuildServers = true,
            Properties =
            [
                ("PublishAddin", "true"),
                ("RestorePackagesPath", restoreFolder.Path),
                ("RestoreFallbackFolders", userPackagesPath)
            ]
        }, new CommandExecutionOptions
        {
            EnvironmentVariables = new Dictionary<string, string?>
            {
                [PackagesVariable] = packagesFolder.Path
            }
        }, cancellationToken);
    }
}
