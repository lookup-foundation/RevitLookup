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

using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Threading;

/// <summary>
///     Starts the requests and the picks in the emulated Revit.
/// </summary>
/// <param name="revit">The Revit that processes the requests.</param>
/// <param name="timeProvider">The clock of the delay.</param>
internal sealed class RevitThread(EmulatedRevit revit, TimeProvider timeProvider) : IRevitThread
{
    private volatile Task? _delay;

    /// <summary>
    ///     Gets a value indicating whether the requests wait for the clock, a dialog, or a command.
    /// </summary>
    public bool IsWaiting => revit.WaitReason is not null || revit.Session.IsWaiting || _delay is { IsCompleted: false };

    /// <inheritdoc />
    public bool TryPost(Action action)
    {
        _ = RunAsync(action);

        return true;
    }

    /// <summary>
    ///     Requests one call of an action that waits for a person.
    /// </summary>
    /// <param name="action">The action.</param>
    /// <returns>The value is always <see langword="true" />.</returns>
    public bool TryPostInteraction(Action action)
    {
        return TryPost(action);
    }

    /// <summary>
    ///     Ends the active command as the Esc key does.
    /// </summary>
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
        await revit.Ready;

        if (revit.Delay is { Ticks: > 0 } delay)
        {
            _delay = Task.Delay(delay, timeProvider);
            await _delay;
        }

        // A dialog or a command opens during the delay
        while (!await Task.Run(() => revit.TryRun(action)))
        {
            await revit.Ready;
        }
    }
}
