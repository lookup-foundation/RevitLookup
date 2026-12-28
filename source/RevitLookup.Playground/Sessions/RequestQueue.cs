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

using RevitLookup.Contracts.Errors;

namespace RevitLookup.Playground.Sessions;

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

    private readonly SemaphoreSlim _turn = new(1, 1);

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
        await WaitForTurnAsync(cancellationToken);
        try
        {
            if (GetDuration(revit.Delay) is { Ticks: > 0 } duration)
            {
                await Task.Delay(duration, timeProvider, cancellationToken);
            }

            var result = revit.Run(request);
            await Task.Delay(getDuration(result), timeProvider, CancellationToken.None);

            return result;
        }
        finally
        {
            _turn.Release();
        }
    }

    /// <summary>
    ///     Returns the time that Revit needs for a request.
    /// </summary>
    /// <param name="delay">The setting of the developer.</param>
    /// <returns>The time.</returns>
    /// <remarks>
    ///     The numbers are the limits of <see href="https://www.nngroup.com/articles/response-times-3-important-limits/">Response Times: The 3 Important Limits</see>:
    ///     0.1 seconds for an instant reaction and 1 second for an uninterrupted flow of thought.
    /// </remarks>
    private static TimeSpan GetDuration(ResponseDelay delay)
    {
        return delay switch
        {
            ResponseDelay.Short => TimeSpan.FromSeconds(0.1),
            ResponseDelay.Long => TimeSpan.FromSeconds(1),
            _ => TimeSpan.Zero
        };
    }

    private async Task WaitForTurnAsync(CancellationToken cancellationToken)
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

            await _turn.WaitAsync(cancellationToken);
            if (revit.WaitReason is null)
            {
                return;
            }

            // A dialog or a command opened while the previous requests had their turn
            _turn.Release();
        }
    }
}
