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

using Microsoft.VisualStudio.Threading;
using RevitLookup.Contracts.Errors;

namespace RevitLookup.Playground.Revit.Sessions;

/// <summary>
///     Represents the queue of the requests for the Revit thread.
/// </summary>
/// <param name="revit">The Revit that processes one request at a time.</param>
/// <param name="timeProvider">The clock of the delays and the time limits.</param>
internal sealed class RequestQueue(EmulatedRevit revit, TimeProvider timeProvider)
{
    /// <summary>
    ///     The time that a request waits for a dialog or a command.
    /// </summary>
    public static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(30);

    /// <summary>
    ///     The turn of a request.
    /// </summary>
    /// <remarks>The next request continues on its own synchronization context. <see cref="SemaphoreSlim" /> would continue it on a thread of the pool first, and the clock of a test could advance before that.</remarks>
    private readonly AsyncSemaphore _turn = new(1);

    /// <summary>
    ///     Processes a request after the previous ones.
    /// </summary>
    /// <typeparam name="TResult">The type of the response.</typeparam>
    /// <param name="request">The function that creates the response.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the response.
    /// </returns>
    /// <exception cref="ContractException">A dialog or a command blocked Revit longer than <see cref="TimeLimit" />.</exception>
    public Task<TResult> RunAsync<TResult>(Func<TResult> request, CancellationToken cancellationToken)
    {
        return RunAsync(request, static _ => TimeSpan.Zero, cancellationToken);
    }

    /// <summary>
    ///     Processes a request with slow members after the previous ones.
    /// </summary>
    /// <typeparam name="TResult">The type of the response.</typeparam>
    /// <param name="request">The function that creates the response.</param>
    /// <param name="getDuration">The function that returns the time of the slow members.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the response.
    /// </returns>
    /// <exception cref="ContractException">A dialog or a command blocked Revit longer than <see cref="TimeLimit" />.</exception>
    /// <remarks>The cancellation doesn't interrupt a slow member, because Revit completes each call.</remarks>
    public async Task<TResult> RunAsync<TResult>(Func<TResult> request, Func<TResult, TimeSpan> getDuration, CancellationToken cancellationToken)
    {
        using var turn = await WaitForTurnAsync(cancellationToken);

        if (revit.Delay is { Ticks: > 0 } delay)
        {
            await Task.Delay(delay, timeProvider, cancellationToken);
        }

        var result = revit.Run(request);
        await Task.Delay(getDuration(result), timeProvider, CancellationToken.None);

        return result;
    }

    private async Task<AsyncSemaphore.Releaser> WaitForTurnAsync(CancellationToken cancellationToken)
    {
        var startTimestamp = timeProvider.GetTimestamp();

        while (true)
        {
            var waitReason = revit.WaitReason;
            var remainingTime = TimeLimit - timeProvider.GetElapsedTime(startTimestamp);

            try
            {
                await revit.Ready.WaitAsync(remainingTime > TimeSpan.Zero ? remainingTime : TimeSpan.Zero, timeProvider, cancellationToken);
            }
            catch (TimeoutException)
            {
                throw new ContractException(new RequestTimeoutError { WaitReason = revit.WaitReason ?? waitReason ?? default });
            }

            var turn = await _turn.EnterAsync(cancellationToken);
            if (revit.WaitReason is null)
            {
                return turn;
            }

            // A dialog or a command opened while the previous requests had their turn
            turn.Dispose();
        }
    }
}
