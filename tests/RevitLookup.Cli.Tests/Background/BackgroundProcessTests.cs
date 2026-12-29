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

using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Cli.Background;
using RevitLookup.Cli.Commands;

namespace RevitLookup.Cli.Tests.Background;

internal sealed class BackgroundProcessTests
{
    [Test]
    public async Task Run_FiveMinutesAfterLastConnection_Ends(CancellationToken cancellationToken)
    {
        // Arrange
        using var table = new TestTable();
        var revit = await table.OpenRevitAsync(processId: 100, cancellationToken);
        await Assert.That(table.IsRunning).IsTrue();

        // Act
        table.TimeProvider.Advance(TimeSpan.FromMinutes(10));
        var result = await table.RunAsync(["session", "list"], cancellationToken);
        revit.Dispose();

        // The background process receives the end of the connection after a delay
        await TestTable.WaitAsync(() =>
        {
            table.TimeProvider.Advance(TimeSpan.FromMinutes(5));

            return !table.IsRunning;
        }, cancellationToken);

        // Assert
        await Assert.That(result.Error).IsEmpty().Because("the open connection prevents the end");
    }

    [Test]
    public async Task Run_RunningProcess_EndsSecondProcess(CancellationToken cancellationToken)
    {
        // Arrange
        using var table = new TestTable();
        await table.OpenRevitAsync(processId: 100, cancellationToken);
        using var stop = new CancellationTokenSource();
        var secondProcess = new Thread(() => BackgroundProcess.Run(table.RevitVersion, new SessionTable(), updates: null, TimeProvider.System, NullLogger.Instance, stop.Token)) { IsBackground = true };

        // Act
        secondProcess.Start();
        var isEnded = secondProcess.Join(TimeSpan.FromMilliseconds(100));
        var result = await table.RunAsync(["session", "list"], cancellationToken);

        // Assert
        await Assert.That(isEnded).IsFalse().Because("the second process waits for the end of the first one");
        await Assert.That(result.ExitCode).IsEqualTo(CommandLine.Success);
        await stop.CancelAsync();
    }
}
