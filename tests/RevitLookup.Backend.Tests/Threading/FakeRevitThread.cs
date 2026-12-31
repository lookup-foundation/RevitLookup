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
using RevitLookup.Testing.Timing;

namespace RevitLookup.Backend.Tests.Threading;

/// <summary>
///     Represents a Revit thread that runs a posted action when a test calls <see cref="RunIdle" />.
/// </summary>
internal sealed class FakeRevitThread : IRevitThread
{
    private readonly Lock _lock = new();
    private Action? _postedAction;

    /// <summary>
    ///     Gets or sets a value indicating whether Revit refuses the external events.
    /// </summary>
    public bool IsRefusing { get; set; }

    /// <summary>
    ///     Gets or sets the state that blocks Revit.
    /// </summary>
    public WaitReason WaitReason { get; set; } = WaitReason.CommandActive;

    /// <summary>
    ///     Gets a value indicating whether an action waits for an idle moment.
    /// </summary>
    public bool HasPostedAction
    {
        get
        {
            lock (_lock)
            {
                return _postedAction is not null;
            }
        }
    }

    /// <inheritdoc />
    public bool TryPost(Action action)
    {
        lock (_lock)
        {
            if (IsRefusing)
            {
                return false;
            }

            _postedAction = action;

            return true;
        }
    }

    /// <inheritdoc />
    public WaitReason GetWaitReason()
    {
        return WaitReason;
    }

    /// <summary>
    ///     Runs the posted action, as Revit does at an idle moment.
    /// </summary>
    /// <returns><see langword="true" /> if an action was posted; otherwise, <see langword="false" />.</returns>
    public bool RunIdle()
    {
        Action? action;

        lock (_lock)
        {
            action = _postedAction;
            _postedAction = null;
        }

        action?.Invoke();

        return action is not null;
    }

    /// <summary>
    ///     Runs the posted actions until the queue posts none.
    /// </summary>
    public void RunAll()
    {
        while (RunIdle())
        {
        }
    }

    /// <summary>
    ///     Waits until an action waits for an idle moment.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    public Task WaitForPostAsync(CancellationToken cancellationToken)
    {
        return Polling.WaitUntilAsync(() => HasPostedAction, cancellationToken);
    }
}
