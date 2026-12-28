using ModularPipelines.Options;

namespace Build.Azure;

/// <summary>
///     Defines a contract that runs the commands of AzureSignTool.
/// </summary>
public interface IAzureSignTool
{
    /// <summary>
    ///     Signs files with a certificate of Azure Key Vault.
    /// </summary>
    /// <param name="options">The options of the command.</param>
    /// <param name="executionOptions">The options of the command execution, or <see langword="null" /> for the default options.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous command execution.
    ///     The task result contains the result of the command.
    /// </returns>
    Task<CommandResult> SignAsync(AzureSignToolSignOptions options, CommandExecutionOptions? executionOptions = null, CancellationToken cancellationToken = default);
}
