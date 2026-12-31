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
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Cli.Background;
using RevitLookup.Contracts.Background;
using RevitLookup.Playground.Revit;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Testing.Sessions;
using RevitLookup.Testing.Timing;
using TUnit.Assertions.Enums;

namespace RevitLookup.Cli.Tests.Background;

internal sealed class SessionRegistrationTests
{
    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    public async Task Run_CrashedBackgroundProcess_StartsItAgain(CancellationToken cancellationToken)
    {
        // Arrange
        var revitVersion = TestTable.CreateVersion();
        using var revit = new TestRevit(revitVersion, processId: 100, CliExecutable.Path, _timeProvider, NullLogger.Instance);
        await TestTable.WaitForSessionsAsync(revitVersion, static sessions => sessions.Count == 1, cancellationToken);
        var firstProcessId = revit.Registration.BackgroundProcessId!.Value;

        // Act
        await KillAsync(firstProcessId, cancellationToken);
        await Polling.WaitUntilAsync(() => IsRestarted(revit, firstProcessId), cancellationToken);
        await TestTable.WaitForSessionsAsync(revitVersion, sessions =>
        {
            _timeProvider.Advance(TimeSpan.FromSeconds(5));

            return sessions.Count == 1;
        }, cancellationToken);

        // Assert
        await KillAsync(revit.Registration.BackgroundProcessId.Value, cancellationToken);
        await Assert.That(revit.Completion.IsCompleted).IsFalse();
    }

    [Test]
    public async Task Run_ThirdFailure_ConnectsOnlyToRunningProcess(CancellationToken cancellationToken)
    {
        // Arrange
        var logger = new FakeLogger();
        var revitVersion = TestTable.CreateVersion();
        using var stop = new CancellationTokenSource();
        using var revit = new TestRevit(revitVersion, processId: 100, "RevitLookup.Missing", _timeProvider, logger);

        // Act
        await Polling.WaitUntilAsync(() =>
        {
            _timeProvider.Advance(TimeSpan.FromSeconds(5));

            return logger.Collector.GetSnapshot().Any(static record => record.Level is LogLevel.Error);
        }, cancellationToken);

        var process = new Thread(() => BackgroundProcess.Run(revitVersion, new SessionTable(), updates: null, TimeProvider.System, NullLogger.Instance, stop.Token)) { IsBackground = true };
        process.Start();
        await TestTable.WaitForSessionsAsync(revitVersion, sessions =>
        {
            _timeProvider.Advance(TimeSpan.FromSeconds(5));

            return sessions.Count == 1;
        }, cancellationToken);

        // Assert
        await Assert.That(logger.Collector.GetSnapshot().Select(static record => record.Level)).IsEquivalentTo([LogLevel.Warning, LogLevel.Warning, LogLevel.Warning, LogLevel.Error], CollectionOrdering.Matching);
        await stop.CancelAsync();
        process.Join();
    }

    [Test]
    public async Task Run_DifferentMajorVersion_Ends(CancellationToken cancellationToken)
    {
        // Arrange
        var revitVersion = TestTable.CreateVersion();
        var logger = new FakeLogger();
        await using var background = new TestBackground(revitVersion, new IncompatibleTable("2.0", "2028.0.0"));

        // Act
        using var revit = new TestRevit(revitVersion, processId: 100, CliExecutable.Path, _timeProvider, logger);
        await revit.Completion.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(logger.Collector.GetSnapshot().Select(static record => record.Level)).IsEquivalentTo([LogLevel.Error]);
    }

    [Test]
    public async Task Run_CancellationBetweenAttempts_Ends(CancellationToken cancellationToken)
    {
        // Arrange
        var logger = new FakeLogger();
        using var addin = new EmulatedAddin(EmulatedAddin.RevitVersions[^1], ModelSize.Medium, TimeProvider.System, NullLoggerFactory.Instance);
        using var registration = new SessionRegistration("RevitLookup.Missing", new TestSession(addin.Session, TestTable.CreateVersion()), addin.CreateCommandContracts, _timeProvider, logger);
        using var stop = new CancellationTokenSource();
        var completion = registration.RunAsync(stop.Token);
        await Polling.WaitUntilAsync(() => logger.Collector.GetSnapshot().Any(static record => record.Level is LogLevel.Warning), cancellationToken);

        // Act
        await stop.CancelAsync();

        // Assert
        await completion.WaitAsync(cancellationToken);
    }

    private bool IsRestarted(TestRevit revit, int previousProcessId)
    {
        _timeProvider.Advance(TimeSpan.FromSeconds(5));

        return revit.Registration.BackgroundProcessId != previousProcessId;
    }

    private static async Task KillAsync(int processId, CancellationToken cancellationToken)
    {
        using var process = Process.GetProcessById(processId);
        process.Kill();

        await process.WaitForExitAsync(cancellationToken);
    }
}
