using ModularPipelines.Context;
using ModularPipelines.Options;

namespace Build.Komac;

/// <summary>
///     Provides the commands of Komac that the pipeline runs through the command line.
/// </summary>
internal sealed class KomacTool(ICommandContext command) : IKomac
{
    /// <inheritdoc />
    public Task<CommandResult> ListVersionsAsync(KomacListVersionsOptions options, CommandExecutionOptions? executionOptions = null, CancellationToken cancellationToken = default)
    {
        return command.ExecuteCommandLineToolAsync(options, executionOptions, cancellationToken);
    }

    /// <inheritdoc />
    public Task<CommandResult> SyncForkAsync(KomacSyncForkOptions options, CommandExecutionOptions? executionOptions = null, CancellationToken cancellationToken = default)
    {
        return command.ExecuteCommandLineToolAsync(options, executionOptions, cancellationToken);
    }

    /// <inheritdoc />
    public Task<CommandResult> UpdateAsync(KomacUpdateOptions options, CommandExecutionOptions? executionOptions = null, CancellationToken cancellationToken = default)
    {
        return command.ExecuteCommandLineToolAsync(options, executionOptions, cancellationToken);
    }
}
