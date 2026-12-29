using Build.Pipeline.Compilation.Executables;
using Build.Pipeline.Compilation.Revit;
using Build.Pipeline.Signing.Vault;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using ModularPipelines.FileSystem;

namespace Build.Pipeline.Signing;

/// <summary>
///     Represents the pipeline step that signs the assemblies of the add-in, the window, the command line, its launcher, the updater, and the custom actions before the packages are created.
/// </summary>
/// <param name="signingOptions">The Azure Key Vault and the certificate that sign the files.</param>
/// <remarks>The step also signs the assemblies of the referenced packages that have no signature.</remarks>
[DependsOn<PublishAddinModule>]
[DependsOn<PublishNativeExecutablesModule>]
[DependsOn<InstallAzureSignToolModule>]
public sealed partial class SignAssembliesModule(IOptions<SigningOptions> signingOptions) : Module<CommandResult>
{
    /// <inheritdoc />
    protected override async Task<CommandResult> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var toolResult = await context.GetModule<InstallAzureSignToolModule>();
        var addinsResult = await context.GetModule<PublishAddinModule>();
        var executablesResult = await context.GetModule<PublishNativeExecutablesModule>();
        var executables = executablesResult.Value;

        FolderPath[] targetFolders =
        [
            executables.Desktop,
            executables.Cli,
            executables.Launcher,
            executables.Updater,
            executables.CustomActions,
            .. addinsResult.Value.Select(publishedAddin => publishedAddin.Directory)
        ];

        var targetFiles = targetFolders
            .SelectMany(folder => folder.GetFiles(file => file.Extension is ".dll" or ".exe"))
            .ToArray();

        LogSigningFiles(context.Logger, targetFiles.Length);

        return await context.Tools.AzureSignTool.SignAsync(toolResult.Value, signingOptions.Value, targetFiles, cancellationToken);
    }

    [LoggerMessage(LogLevel.Information, "Signing {Count} files")]
    private static partial void LogSigningFiles(ILogger logger, int count);
}
