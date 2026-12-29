using Build.Pipeline.Compilation.Executables;
using Build.Pipeline.Compilation.Revit;
using Build.Pipeline.Signing;
using ModularPipelines.Context;
using ModularPipelines.FileSystem;

namespace Build.Pipeline.Packaging;

/// <summary>
///     Represents the pipeline step that copies the window, the command line, and the updater to the published add-in of each version of Revit.
/// </summary>
/// <remarks>When the pipeline signs the release, the step copies the signed executables.</remarks>
[DependsOn<PublishAddinModule>]
[DependsOn<PublishNativeExecutablesModule>]
[DependsOn<SignAssembliesModule>(Optional = true)]
public sealed class IncludeExecutablesModule : Module<PublishedAddin[]>
{
    /// <summary>
    ///     The name of the folder with the files of the add-in, next to <c>RevitLookup.addin</c>.
    /// </summary>
    private const string AddinFolderName = "RevitLookup";

    /// <inheritdoc />
    protected override async Task<PublishedAddin[]> ExecuteAsync(IModuleContext context, CancellationToken cancellationToken)
    {
        var addinsResult = await context.GetModule<PublishAddinModule>();
        var executablesResult = await context.GetModule<PublishNativeExecutablesModule>();
        var addins = addinsResult.Value;
        var executables = executablesResult.Value;

        foreach (var addin in addins)
        {
            var addinFolder = addin.Directory.GetFolder(AddinFolderName);
            await CopyAsync(executables.Desktop, addinFolder.GetFolder("Desktop"), cancellationToken);
            await CopyAsync(executables.Cli, addinFolder.GetFolder("Cli"), cancellationToken);
            await CopyAsync(executables.Updater, addinFolder.GetFolder("Updater"), cancellationToken);
        }

        return addins;
    }

    /// <summary>
    ///     Copies the files of a published executable without the debug symbols.
    /// </summary>
    /// <exception cref="InvalidOperationException">The source has no files, or the destination contains files of another build.</exception>
    internal static async Task CopyAsync(FolderPath source, FolderPath destination, CancellationToken cancellationToken)
    {
        var files = source
            .GetFiles(file => file.Extension != ".pdb")
            .ToArray();

        if (files.Length == 0)
        {
            throw new InvalidOperationException($"Cannot add the executable to the add-in. The directory '{source.Path}' has no files. Check the output of the publish command of the project.");
        }

        if (destination.Exists && destination.GetFiles(_ => true).Any())
        {
            throw new InvalidOperationException($"Cannot add the executable to the add-in. The directory '{destination.Path}' contains files of another build. Publish the add-in without the executables.");
        }

        foreach (var file in files)
        {
            var target = destination.GetFile(Path.GetRelativePath(source.Path, file.Path));
            await target.Folder!.CreateAsync(cancellationToken);
            await file.CopyToAsync(target.Path, cancellationToken);
        }
    }
}
