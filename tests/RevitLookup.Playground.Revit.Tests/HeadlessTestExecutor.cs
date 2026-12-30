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

using Avalonia.Headless;
using Avalonia.Logging;
using RevitLookup.Desktop.Tests;
using TUnit.Core.Interfaces;

namespace RevitLookup.Playground.Revit.Tests;

/// <summary>
///     Runs a test on the user interface thread of a headless session.
/// </summary>
internal sealed class HeadlessTestExecutor : ITestExecutor
{
    private static readonly HeadlessUnitTestSession Session = HeadlessUnitTestSession.StartNew(typeof(HeadlessApplication));

    /// <inheritdoc />
    public async ValueTask ExecuteTest(TestContext context, Func<ValueTask> action)
    {
        // The session blocks its thread when it receives a canceled token before the end of the test, and the test has the same token
        await Session.Dispatch(async () =>
        {
            var bindingErrors = new BindingErrorSink();
            Logger.Sink = bindingErrors;
            await action();
            await Assert.That(bindingErrors.Errors).IsEmpty().Because("the property has no value after an error of its binding");

            return true;
        }, CancellationToken.None);
    }
}
