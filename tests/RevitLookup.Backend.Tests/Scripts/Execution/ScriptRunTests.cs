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
using RevitLookup.Backend.Scripts.Execution;
using RevitLookup.Contracts.Scripts;

namespace RevitLookup.Backend.Tests.Scripts.Execution;

internal sealed class ScriptRunTests
{
    [Test]
    public async Task StartAsync_ClientEndsEnumeration_ReleasesTokenAfterScript(CancellationToken cancellationToken)
    {
        // Arrange
        var scriptEnd = new TaskCompletionSource<ExitOutput>();
        var runToken = CancellationToken.None;

        // Act
        await foreach (var _ in ScriptRun.StartAsync(RunAsync, CancellationToken.None, cancellationToken).WithCancellation(cancellationToken))
        {
            break;
        }

        // Assert
        await Assert.That(runToken.WaitHandle.WaitOne(TimeSpan.Zero)).IsTrue().Because("the script can use its token until its end");

        scriptEnd.SetResult(new ExitOutput { ExitCode = 0, HasUndoneChanges = false });
        await Assert.That(() => runToken.WaitHandle).Throws<ObjectDisposedException>();
        return;

        Task<ExitOutput> RunAsync(ScriptOutputBuffer output, CancellationToken token)
        {
            runToken = token;
            output.Write("text", isError: false);

            return scriptEnd.Task;
        }
    }
}
#endif
