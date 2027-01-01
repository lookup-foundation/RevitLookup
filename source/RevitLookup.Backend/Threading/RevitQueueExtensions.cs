// Copyright (c) Lookup Foundation and Contributors
// 
// Permission to use, copy, modify, and distribute this software in
// object code form for any purpose and without fee is hereby granted,
// provided that the above copyright notice appears in all copies and
// that both that copyright notice and the limited warranty and
// restricted rights notice below appear in all supporting
// documentation.
// 
// THIS PROGRAM IS PROVIDED "AS IS" AND WITH ALL FAULTS.
// NO IMPLIED WARRANTY OF MERCHANTABILITY OR FITNESS FOR A PARTICULAR USE IS PROVIDED.
// THERE IS NO GUARANTEE THAT THE OPERATION OF THE PROGRAM WILL BE
// UNINTERRUPTED OR ERROR FREE.

using Microsoft.Extensions.Logging;
using RevitLookup.Contracts.Errors;

namespace RevitLookup.Backend.Threading;

/// <summary>
///     Contains extension members for <see cref="RevitQueue" />.
/// </summary>
internal static partial class RevitQueueExtensions
{
    /// <summary>
    ///     Defines extension members for <see cref="RevitQueue" />.
    /// </summary>
    /// <param name="queue">The queue of the Revit thread.</param>
    extension(RevitQueue queue)
    {
        /// <summary>
        ///     Runs a request that no client waits for on the Revit thread.
        /// </summary>
        /// <param name="createSteps">The function that creates the steps of the request.</param>
        /// <param name="logger">The logger of a failure.</param>
        /// <returns>A task that represents the asynchronous request.</returns>
        /// <remarks>If the request exceeds the time limit of the queue, the method repeats all steps. The disposal of the queue ends the request.</remarks>
        public async Task RunWhenReadyAsync(Func<IEnumerable<object?>> createSteps, ILogger logger)
        {
            while (true)
            {
                try
                {
                    await queue.RunAsync(createSteps.Invoke(), CancellationToken.None).ConfigureAwait(false);

                    return;
                }
                catch (ContractException exception) when (exception.Error is RequestTimeoutError)
                {
                    // A dialog, a command, or a script is active, and the request waits for its end
                }
                catch (Exception exception) when (exception is OperationCanceledException or ObjectDisposedException)
                {
                    // The session of Revit ends together with the queue
                    return;
                }
                catch (Exception exception)
                {
                    LogRequestFailed(logger, exception);

                    return;
                }
            }
        }
    }

    [LoggerMessage(LogLevel.Error, "Request without a waiting client failed; the add-in does not repeat it")]
    private static partial void LogRequestFailed(ILogger logger, Exception exception);
}
