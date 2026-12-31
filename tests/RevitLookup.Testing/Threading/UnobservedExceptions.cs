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

using System.Collections.Concurrent;

namespace RevitLookup.Testing.Threading;

/// <summary>
///     Collects the exceptions of tasks that no code reads.
/// </summary>
internal static class UnobservedExceptions
{
    /// <summary>
    ///     Runs an operation and waits until the garbage collector removes its failed task or the runtime reports its unread exception.
    /// </summary>
    /// <param name="message">A text that only the exception of the test contains. The other tests of the process raise the same event.</param>
    /// <param name="operation">The operation that returns the failed task. A strong reference to the task prevents its collection.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the messages of the unread exceptions.
    /// </returns>
    public static async Task<IReadOnlyCollection<string>> CollectAsync(string message, Func<Task<WeakReference>> operation, CancellationToken cancellationToken)
    {
        var messages = new ConcurrentQueue<string>();
        TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;

        try
        {
            var failedTask = await operation();

            // TUnit stores each reported exception, and the reference remains alive
            while (failedTask.IsAlive && messages.IsEmpty)
            {
                cancellationToken.ThrowIfCancellationRequested();

                // Until the next turn, the call stack contains the completed operation with its variables
                await Task.Yield();
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }
        }
        finally
        {
            TaskScheduler.UnobservedTaskException -= OnUnobservedTaskException;
        }

        return messages;

        void OnUnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs eventArgs)
        {
            foreach (var exception in eventArgs.Exception.Flatten().InnerExceptions.Where(exception => exception.Message.Contains(message)))
            {
                messages.Enqueue(exception.Message);
            }
        }
    }
}
