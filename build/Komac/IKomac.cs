using ModularPipelines.Options;

namespace Build.Komac;

/// <summary>
///     Defines a contract that runs the commands of Komac.
/// </summary>
/// <seealso href="https://github.com/russellbanks/Komac">Komac</seealso>
public interface IKomac
{
    /// <summary>
    ///     Lists the published versions of a WinGet package.
    /// </summary>
    /// <param name="options">The options of the command.</param>
    /// <param name="executionOptions">The options of the command execution, or <see langword="null" /> for the default options.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous command execution.
    ///     The task result contains the result of the command.
    /// </returns>
    Task<CommandResult> ListVersionsAsync(KomacListVersionsOptions options, CommandExecutionOptions? executionOptions = null, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Updates the fork of the account from the WinGet community repository.
    /// </summary>
    /// <param name="options">The options of the command.</param>
    /// <param name="executionOptions">The options of the command execution, or <see langword="null" /> for the default options.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous command execution.
    ///     The task result contains the result of the command.
    /// </returns>
    Task<CommandResult> SyncForkAsync(KomacSyncForkOptions options, CommandExecutionOptions? executionOptions = null, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Submits a new version of an existing WinGet package.
    /// </summary>
    /// <param name="options">The options of the command.</param>
    /// <param name="executionOptions">The options of the command execution, or <see langword="null" /> for the default options.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous command execution.
    ///     The task result contains the result of the command.
    /// </returns>
    Task<CommandResult> UpdateAsync(KomacUpdateOptions options, CommandExecutionOptions? executionOptions = null, CancellationToken cancellationToken = default);
}
