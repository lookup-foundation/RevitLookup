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

namespace RevitLookup.Desktop.Tests;

/// <summary>
///     Runs a test on its own thread, beside the tests on the user interface thread.
/// </summary>
/// <remarks>
///     All continuations of the test run on this thread, as the view models require it.
///     The test creates no object of Avalonia: the first one selects the user interface thread of the process.
/// </remarks>
internal sealed class SeparateThreadTestExecutor : ITestExecutor
{
    /// <inheritdoc />
    public async ValueTask ExecuteTest(TestContext context, Func<ValueTask> action)
    {
        await Task.Factory.StartNew(() => Run(action), CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    private static void Run(Func<ValueTask> action)
    {
        var synchronizationContext = new SingleThreadedSynchronizationContext();
        var frame = new SingleThreadedSynchronizationContext.Frame();
        var completion = new TaskCompletionSource();

        synchronizationContext.Post(async _ =>
        {
            try
            {
                await action();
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
