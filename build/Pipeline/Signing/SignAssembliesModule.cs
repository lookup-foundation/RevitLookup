using Build.Pipeline.Compilation.Executables;
using Build.Pipeline.Compilation.Revit;
using Build.Pipeline.Signing.Vault;
using Build.Pipeline.Versioning;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ModularPipelines.Context;
using ModularPipelines.FileSystem;
using Sourcy.DotNet;

namespace Build.Pipeline.Signing;

/// <summary>
///     Represents the pipeline step that signs the assemblies of the add-in, the window, the command line, its launcher, the updater, and the custom actions before the packages are created.
/// </summary>
/// <param name="signingOptions">The Azure Key Vault and the certificate that sign the files.</param>
/// <remarks>
///     <para>The step also signs the assemblies of the referenced packages that have no signature.</para>
///     <para>The NuGet package takes the library of the descriptors from the output directory of its project. The step signs the library in this directory too.</para>
/// </remarks>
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
            .Concat(addinsResult.Value.Select(publishedAddin => GetDescriptorsLibrary(publishedAddin.Addin)))
            .ToArray();

        LogSigningFiles(context.Logger, targetFiles.Length);

        return await context.Tools.AzureSignTool.SignAsync(toolResult.Value, signingOptions.Value, targetFiles, cancellationToken);
    }

    /// <summary>
    ///     Gets the library of the descriptors in the output directory of its project.
    /// </summary>
    private static FilePath GetDescriptorsLibrary(AddinVersion addin)
    {
        var project = new FilePath(Projects.RevitLookup_Descriptors.FullName);

        return project.Folder!
            .GetFolder("bin")
            .GetFolder(addin.Configuration)
            .GetFile($"{project.NameWithoutExtension}.dll");
    }

    [LoggerMessage(LogLevel.Information, "Signing {Count} files")]
    private static partial void LogSigningFiles(ILogger logger, int count);
}
