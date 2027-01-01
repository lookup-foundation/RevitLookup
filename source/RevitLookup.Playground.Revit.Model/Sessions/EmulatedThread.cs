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
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Playground.Revit.Model.Sessions;

/// <summary>
///     Starts the requests and the picks in the emulated Revit.
/// </summary>
/// <param name="revit">The Revit that processes the requests.</param>
/// <param name="timeProvider">The clock of the delay.</param>
/// <param name="logger">The logger of the failed requests.</param>
internal sealed partial class EmulatedThread(EmulatedRevit revit, TimeProvider timeProvider, ILogger<EmulatedThread> logger) : IRevitThread
{
    private volatile Task? _delay;
    private int _actionCount;

    /// <summary>
    ///     Gets a value indicating whether each posted action ended.
    /// </summary>
    /// <remarks>The client receives a response before the action with its request ends. Revit processes a new request in this action without a delay.</remarks>
    public bool IsIdle => Volatile.Read(ref _actionCount) == 0;

    /// <summary>
    ///     Gets a value indicating whether the requests wait for the clock, a dialog, or a command.
    /// </summary>
    public bool IsWaiting => revit.WaitReason is not null || revit.Session.IsWaiting || _delay is { IsCompleted: false };

    /// <inheritdoc />
    public bool TryPost(Action action)
    {
        Interlocked.Increment(ref _actionCount);
        _ = RunAsync(action);

        return true;
    }

    /// <inheritdoc />
    public bool TryPostInteraction(Action action)
    {
        return TryPost(action);
    }

    /// <inheritdoc />
    public void CancelInteraction()
    {
        revit.IsCommandActive = false;
    }

    /// <inheritdoc />
    public WaitReason GetWaitReason()
    {
        return revit.WaitReason ?? WaitReason.CommandActive;
    }

    private async Task RunAsync(Action action)
    {
        try
        {
            await revit.Ready.ConfigureAwait(false);

            if (revit.Settings.Delay is { Ticks: > 0 } delay)
            {
                _delay = Task.Delay(delay, timeProvider);
                await _delay.ConfigureAwait(false);
            }

            while (!await Task.Run(() => revit.TryRun(action)).ConfigureAwait(false))
            {
                await revit.Ready.ConfigureAwait(false);
            }
        }
        catch (Exception exception)
        {
            LogActionFailed(exception);
        }
        finally
        {
            Interlocked.Decrement(ref _actionCount);
        }
    }

    [LoggerMessage(LogLevel.Error, "Requests of the add-in failed on the emulated Revit thread")]
    private partial void LogActionFailed(Exception exception);
}
