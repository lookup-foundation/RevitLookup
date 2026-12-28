using ModularPipelines.Attributes;
using ModularPipelines.Options;

namespace Build.Azure;

/// <summary>
///     Represents the options that every command of AzureSignTool has.
/// </summary>
/// <remarks>If <see cref="CommandLineToolOptions.Tool" /> is not set, the command runs the <c>azuresigntool</c> executable found in the <c>PATH</c> environment variable.</remarks>
[CliTool("azuresigntool")]
public abstract record AzureSignToolOptions : CommandLineToolOptions;
