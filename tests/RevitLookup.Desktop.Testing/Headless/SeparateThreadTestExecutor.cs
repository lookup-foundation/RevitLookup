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
using TUnit.Core.Interfaces;

namespace RevitLookup.Desktop.Testing.Headless;

/// <summary>
///     Runs a test on a separate thread in parallel with the tests of the window.
/// </summary>
/// <remarks>
///     The continuations of the test and the events of its view models run on this thread one after another.
///     The test must not create an object of Avalonia: the thread of the first object becomes the user interface thread of the process.
/// </remarks>
internal sealed class SeparateThreadTestExecutor : ITestExecutor
{
    /// <inheritdoc />
    public async ValueTask ExecuteTest(TestContext context, Func<ValueTask> action)
    {
        // DedicatedThreadExecutor of TUnit sleeps while it waits for a continuation, and a test with thousands of requests needs much more time with it
        await Task.Factory.StartNew(() => Run(action), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    private static void Run(Func<ValueTask> action)
    {
        var synchronizationContext = new SingleThreadedSynchronizationContext();
        var frame = new SingleThreadedSynchronizationContext.Frame();
        var completion = new TaskCompletionSource();

        // ReSharper disable once AsyncVoidLambda
        synchronizationContext.Post(async _ =>
        {
            try
            {
                await action();
                // The continuations of the requests that the test ended are before this one
                await Task.Yield();
                completion.SetResult();
            }
            catch (Exception exception)
            {
                completion.SetException(exception);
            }

            frame.Continue = false;
        }, null);

        synchronizationContext.PushFrame(frame);
        completion.Task.GetAwaiter().GetResult();
    }
}
