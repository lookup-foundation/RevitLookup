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
}
