using Build.Pipeline.Compilation.Executables;
using Build.Pipeline.Packaging;
using Build.Pipeline.Signing;
using ModularPipelines.Context;
using ModularPipelines.DotNet.Options;
using ModularPipelines.Options;
using Sourcy.DotNet;

namespace Build.Pipeline.Testing;

/// <summary>
///     Represents the pipeline step that creates and installs the MSI packages of the installer tests.
/// </summary>
/// <remarks>
///     The packages require the WiX Toolset and the published custom actions, therefore the step runs after the tests of the solution and only on Windows.
///     The <see cref="CustomActionsVariable" /> environment variable passes the custom actions to the tests.
/// </remarks>
[DependsOn<PublishNativeExecutablesModule>]
[DependsOn<SignAssembliesModule>(Optional = true)]
public sealed class TestInstallersModule : Module
{
    /// <summary>
    ///     The environment variable that contains the path to the library of the custom actions.
    /// </summary>
    /// <remarks>The installer tests read the variable with the same name. If it isn't set, they skip the tests that create a package.</remarks>
    private const string CustomActionsVariable = "REVITLOOKUP_TEST_CUSTOM_ACTIONS";

    /// <inheritdoc />
    protected override async Task ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var executablesResult = await context.GetModule<PublishNativeExecutablesModule>();

        await using var wix = await WixInstallation.InstallAsync(context, cancellationToken);

        await context.Tools.DotNet.TestAsync(new DotNetTestOptions
        {
            Project = Projects.Installer_Msi_Tests.FullName,
            Configuration = "Release",
            NoBuild = true
        }, new CommandExecutionOptions
        {
            EnvironmentVariables = new Dictionary<string, string?>(wix.EnvironmentVariables)
            {
                [CustomActionsVariable] = executablesResult.Value.CustomActionsLibrary.Path
            }
        }, cancellationToken);
    }
}
