using ModularPipelines.FileSystem;

namespace Build.Pipeline.Compilation.Executables;

/// <summary>
///     Represents the output directories of the published Native AOT executables.
/// </summary>
public sealed record PublishNativeExecutablesResult
{
    /// <summary>
    ///     Gets or initializes the output directory of the window.
    /// </summary>
    public required FolderPath Desktop { get; init; }

    /// <summary>
    ///     Gets or initializes the output directory of the command line.
    /// </summary>
    public required FolderPath Cli { get; init; }

    /// <summary>
    ///     Gets or initializes the output directory of the launcher of the command line.
    /// </summary>
    public required FolderPath Launcher { get; init; }

    /// <summary>
    ///     Gets or initializes the output directory of the updater.
    /// </summary>
    public required FolderPath Updater { get; init; }

    /// <summary>
    ///     Gets or initializes the output directory of the custom actions of the installers.
    /// </summary>
    public required FolderPath CustomActions { get; init; }

    /// <summary>
    ///     Gets the library of the custom actions.
    /// </summary>
    public FilePath CustomActionsLibrary => CustomActions.GetFile("Installer.Msi.CustomActions.dll");
}
