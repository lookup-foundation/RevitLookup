using ModularPipelines.Attributes;

namespace Build.Komac;

/// <summary>
///     Represents the options of the <c>komac sync-fork</c> command.
/// </summary>
[CliSubCommand("sync-fork")]
public sealed record KomacSyncForkOptions : KomacOptions;
