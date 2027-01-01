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
using System.Collections.Concurrent;

namespace RevitLookup.Backend.Scripts.Execution;

/// <summary>
///     Returns an asynchronous script to its thread after each <see langword="await" />.
/// </summary>
internal sealed class ScriptSynchronizationContext : SynchronizationContext
{
    private readonly BlockingCollection<(SendOrPostCallback Callback, object? State)> _callbacks = [];

    /// <inheritdoc />
    /// <remarks>After the end of the script, the method ignores the callback.</remarks>
    public override void Post(SendOrPostCallback callback, object? state)
    {
        try
        {
            _callbacks.Add((callback, state));
        }
        catch (InvalidOperationException)
        {
            // An operation that the script didn't await completed after the script
        }
    }

    /// <summary>
    ///     Runs the callbacks on this thread until a task completes.
    /// </summary>
    /// <param name="task">The task of the script.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to end the wait for the task.</param>
    public void Wait(Task task, CancellationToken cancellationToken)
    {
        task.ContinueWith(_ => _callbacks.CompleteAdding(), CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);

        foreach (var (callback, state) in _callbacks.GetConsumingEnumerable(cancellationToken))
        {
            callback.Invoke(state);
        }
    }
}
#endif
