using ModularPipelines.Attributes;
using ModularPipelines.Options;

namespace Build.Komac;

/// <summary>
///     Represents the options that every command of Komac has.
/// </summary>
/// <remarks>If <see cref="CommandLineToolOptions.Tool" /> is not set, the command runs the <c>komac</c> executable found in the <c>PATH</c> environment variable.</remarks>
[CliTool("komac")]
public abstract record KomacOptions : CommandLineToolOptions
{
    /// <summary>
    ///     Gets or initializes the GitHub token that authenticates the requests to the WinGet community repository.
    /// </summary>
    [CliOption("--token")]
    public string? Token { get; init; }
}
