using ModularPipelines.Attributes;

namespace Build.Komac;

/// <summary>
///     Represents the options of the <c>komac update</c> command.
/// </summary>
/// <param name="PackageIdentifier">The identifier of the WinGet package.</param>
/// <example><c>LookupFoundation.RevitLookup.2027</c>.</example>
[CliSubCommand("update")]
public sealed record KomacUpdateOptions([property: CliArgument(Phase = CommandLinePhase.EarlyOperand)] string PackageIdentifier) : KomacOptions
{
    /// <summary>
    ///     Gets or initializes the new version of the package.
    /// </summary>
    [CliOption("--version")]
    public string? Version { get; init; }

    /// <summary>
    ///     Gets or initializes the addresses of the installers of the new version.
    /// </summary>
    [CliOption("--urls")]
    public IReadOnlyList<string>? Urls { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the command submits the pull request without a confirmation.
    /// </summary>
    [CliFlag("--submit")]
    public bool? Submit { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the tool that the manifest shows as its creator.
    /// </summary>
    [CliOption("--created-with")]
    public string? CreatedWith { get; init; }

    /// <summary>
    ///     Gets or initializes the address of the tool that the manifest shows as its creator.
    /// </summary>
    [CliOption("--created-with-url")]
    public string? CreatedWithUrl { get; init; }
}
