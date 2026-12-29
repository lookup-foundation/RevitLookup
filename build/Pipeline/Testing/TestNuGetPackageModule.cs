using Build.Pipeline.Packaging.NuGet;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.Options;
using Sourcy.DotNet;

namespace Build.Pipeline.Testing;

/// <summary>
///     Represents the pipeline step that compiles the sample add-in with the created NuGet packages.
/// </summary>
/// <remarks>The <see cref="PackagesVariable" /> environment variable passes the packages to the tests.</remarks>
[DependsOn<PackNuGetPackageModule>]
public sealed class TestNuGetPackageModule : Module
{
    /// <summary>
    ///     The environment variable that contains the path to the folder with the packages.
    /// </summary>
    /// <remarks>The tests of the package read the variable with the same name. If it isn't set, they skip the compilation of the sample.</remarks>
    private const string PackagesVariable = "REVITLOOKUP_TEST_PACKAGES";

    /// <inheritdoc />
    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var packagesResult = await context.GetModule<PackNuGetPackageModule>();

        await context.Tools.DotNet.TestAsync(new DotNetTestOptions
        {
            Project = Projects.RevitLookup_Architecture_Tests.FullName,
            Configuration = "Release",
            NoBuild = true,
            Arguments = ["--treenode-filter", "/*/*/DescriptorsPackageTests/*"]
        }, new CommandExecutionOptions
        {
            EnvironmentVariables = new Dictionary<string, string?>
            {
                [PackagesVariable] = packagesResult.Value[0].Folder!.Path
            }
        }, cancellationToken);
    }
}
