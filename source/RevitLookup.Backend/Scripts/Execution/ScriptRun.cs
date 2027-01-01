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

#if NET
using System.Runtime.CompilerServices;
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Backend.Scripts.Execution;

/// <summary>
///     Returns the output of a script while the script runs.
/// </summary>
internal static class ScriptRun
{
    /// <summary>
    ///     Starts a script and reads its output.
    /// </summary>
    /// <param name="run">The function that runs the script on its thread.</param>
    /// <param name="connectionToken">The token that is canceled when the connection to the client closes.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to end the run.</param>
    /// <returns>The output and the exit code.</returns>
    /// <remarks>If the client ends the enumeration, the token of the run is canceled. The script can use the token until its end.</remarks>
    public static async IAsyncEnumerable<ScriptOutput> StartAsync(Func<ScriptOutputBuffer, CancellationToken, Task<ExitOutput>> run, CancellationToken connectionToken, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var cancellation = CancellationTokenSource.CreateLinkedTokenSource(connectionToken, cancellationToken);
        var output = new ScriptOutputBuffer(cancellation.Token);
        var completion = RunAsync();

        try
        {
            await foreach (var item in output.ReadAllAsync().ConfigureAwait(false))
            {
                yield return item;
            }

            yield return await completion.ConfigureAwait(false);
        }
        finally
        {
            await cancellation.CancelAsync().ConfigureAwait(false);
            _ = completion.ContinueWith(_ => cancellation.Dispose(), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }

        async Task<ExitOutput> RunAsync()
        {
            try
            {
                return await run.Invoke(output, cancellation.Token).ConfigureAwait(false);
            }
            finally
            {
                output.Complete();
            }
        }
    }
}
#endif
