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

namespace RevitLookup.Backend.Sessions;

/// <summary>
///     Represents the last documents, theme, and background of the views of Revit together with the wait of its requests.
/// </summary>
/// <remarks>Any thread can read the state. The thread that reads the documents updates it.</remarks>
internal sealed class RevitState
{
    private readonly RevitQueue _queue;

    private volatile SessionState _state;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitState" /> class.
    /// </summary>
    /// <param name="queue">The queue that reports the reason for the wait of the requests.</param>
    /// <param name="state">The first documents, theme, and background of the views.</param>
    public RevitState(RevitQueue queue, SessionState state)
    {
        _queue = queue;
        _state = state;

        queue.WaitReasonChanged += (_, _) => RaiseChanged();
    }

    /// <summary>
    ///     An event that is raised after an update and after a change of the wait.
    /// </summary>
    /// <remarks>The thread of the update, the Revit thread, or the thread pool raises the event.</remarks>
    public event EventHandler<SessionState>? Changed;

    /// <summary>
    ///     Gets the documents, the theme, and the background of the views from the last update with the current reason for the wait.
    /// </summary>
    public SessionState Current => _state with { WaitReason = _queue.WaitReason };

    /// <summary>
    ///     Replaces the documents, the theme, and the background of the views.
    /// </summary>
    /// <param name="state">The next documents, theme, and background of the views.</param>
    public void Update(SessionState state)
    {
        _state = state;
        RaiseChanged();
    }

    private void RaiseChanged()
    {
        SessionState state;

        // Another thread can raise a later state during the call, so the last raised state is the current one
        do
        {
            state = Current;
            Changed?.Invoke(this, state);
        } while (state != Current);
    }
}
