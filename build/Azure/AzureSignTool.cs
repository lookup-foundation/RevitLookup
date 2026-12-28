using ModularPipelines.Context;
using ModularPipelines.Options;

namespace Build.Azure;

/// <summary>
///     Provides the commands of AzureSignTool that the pipeline runs through the command line.
/// </summary>
internal sealed class AzureSignTool(ICommandContext command) : IAzureSignTool
{
    /// <inheritdoc />
    public Task<CommandResult> SignAsync(AzureSignToolSignOptions options, CommandExecutionOptions? executionOptions = null, CancellationToken cancellationToken = default)
    {
        return command.ExecuteCommandLineToolAsync(options, executionOptions, cancellationToken);
    }
}
