using ModularPipelines.Attributes;

namespace Build.Komac;

/// <summary>
///     Represents the options of the <c>komac list-versions</c> command.
/// </summary>
/// <param name="PackageIdentifier">The identifier of the WinGet package.</param>
/// <example><c>LookupFoundation.RevitLookup.2027</c>.</example>
[CliSubCommand("list-versions")]
public sealed record KomacListVersionsOptions([property: CliArgument(Phase = CommandLinePhase.EarlyOperand)] string PackageIdentifier) : KomacOptions;
