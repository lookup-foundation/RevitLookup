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

using System.Diagnostics;
using RevitLookup.Contracts.Updates.Installation;

namespace RevitLookup.Contracts.Tests.Updates.Installation;

internal sealed class RevitProcessesTests
{
    [Test]
    public async Task WaitForExit_ConnectedProcess_CompletesAfterItsEnd(CancellationToken cancellationToken)
    {
        // Arrange
        using var process = Process.Start(new ProcessStartInfo(Environment.ProcessPath!, "--list-tests") { RedirectStandardOutput = true, RedirectStandardError = true })!;
        var processes = new RevitProcesses("2027", () => [process.Id]);

        // Act
        var wait = processes.WaitForExitAsync(cancellationToken);
        process.Kill();
        await wait;

        // Assert
        await Assert.That(process.HasExited).IsTrue();
        await Assert.That(processes.IsAnyOpen()).IsFalse();
    }

    [Test]
    public async Task WaitForExit_ClosedProcess_IsComplete(CancellationToken cancellationToken)
    {
        // Arrange
        var processes = new RevitProcesses("2027", static () => [int.MaxValue]);

        // Assert
        await Assert.That(processes.WaitForExitAsync(cancellationToken).IsCompletedSuccessfully).IsTrue();
    }
}
