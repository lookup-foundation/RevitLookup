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
using RevitLookup.Ipc.Background;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.Testing.Sessions;
using RevitLookup.Testing.Timing;
using TUnit.Assertions.Enums;

namespace RevitLookup.Cli.Tests.Background;

internal sealed class SessionRegistryConnectionTests
{
    private readonly FakeTimeProvider _timeProvider = new();

    [Test]
    public async Task Run_CrashedBackgroundProcess_StartsItAgain(CancellationToken cancellationToken)
    {
        // Arrange
        var revitVersion = TestRegistry.CreateVersion();
        using var revit = new RegisteredRevit(revitVersion, processId: 100, CliExecutable.Path, _timeProvider, NullLogger.Instance);
        await TestRegistry.WaitForSessionsAsync(revitVersion, static sessions => sessions.Count == 1, cancellationToken);
        var firstProcessId = revit.Connection.BackgroundProcessId!.Value;

        // Act
        await KillAsync(firstProcessId, cancellationToken);
        await Polling.WaitUntilAsync(() => IsRestarted(revit, firstProcessId), cancellationToken);
        await TestRegistry.WaitForSessionsAsync(revitVersion, sessions =>
        {
            _timeProvider.Advance(TimeSpan.FromSeconds(5));

            return sessions.Count == 1;
        }, cancellationToken);

        // Assert
        await KillAsync(revit.Connection.BackgroundProcessId.Value, cancellationToken);
        await Assert.That(revit.Completion.IsCompleted).IsFalse();
    }

    [Test]
    public async Task Run_ThirdFailure_ConnectsOnlyToRunningProcess(CancellationToken cancellationToken)
    {
        // Arrange
        var logger = new FakeLogger();
        var revitVersion = TestRegistry.CreateVersion();
        using var revit = new RegisteredRevit(revitVersion, processId: 100, "RevitLookup.Missing", _timeProvider, logger);

        // Act
        await Polling.WaitUntilAsync(() =>
        {
            _timeProvider.Advance(TimeSpan.FromSeconds(5));

            return logger.Collector.GetSnapshot().Any(static record => record.Level is LogLevel.Error);
        }, cancellationToken);

        using var registry = new TestRegistry(revitVersion: revitVersion);
        await TestRegistry.WaitForSessionsAsync(revitVersion, sessions =>
        {
            _timeProvider.Advance(TimeSpan.FromSeconds(5));

            return sessions.Count == 1;
        }, cancellationToken);

        // Assert
        await Assert.That(logger.Collector.GetSnapshot().Select(static record => record.Level)).IsEquivalentTo([LogLevel.Warning, LogLevel.Warning, LogLevel.Warning, LogLevel.Error], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Run_DifferentMajorVersion_Ends(CancellationToken cancellationToken)
    {
        // Arrange
        var revitVersion = TestRegistry.CreateVersion();
        var logger = new FakeLogger();
        await using var background = new TestBackground(revitVersion, new IncompatibleRegistry("2.0", "2028.0.0"));

        // Act
        using var revit = new RegisteredRevit(revitVersion, processId: 100, CliExecutable.Path, _timeProvider, logger);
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
        using var connection = new SessionRegistryConnection("RevitLookup.Missing", ProductFolderOptions.DefaultName, new TestSession(addin.Session, TestRegistry.CreateVersion()), addin.CreateCommandContracts, _timeProvider, logger);
        using var stop = new CancellationTokenSource();
        var completion = connection.RunAsync(stop.Token);
        await Polling.WaitUntilAsync(() => logger.Collector.GetSnapshot().Any(static record => record.Level is LogLevel.Warning), cancellationToken);

        // Act
        await stop.CancelAsync();

        // Assert
        await completion.WaitAsync(cancellationToken);
    }

    [Test]
    public async Task Run_SessionFailsAfterDisposal_Ends(CancellationToken cancellationToken)
    {
        // Arrange
        var logger = new FakeLogger();
        var session = new FakeSession { Failure = new ObjectDisposedException("RevitQueue") };
        var connection = new SessionRegistryConnection("RevitLookup.Missing", ProductFolderOptions.DefaultName, session, static () => throw new NotSupportedException(), _timeProvider, logger);

        // Act
        connection.Dispose();
        await connection.RunAsync(CancellationToken.None).WaitAsync(cancellationToken);

        // Assert
        await Assert.That(logger.Collector.GetSnapshot()).HasSingleItem().And.Contains(record => record.Exception == session.Failure);
    }

    private bool IsRestarted(RegisteredRevit revit, int previousProcessId)
    {
        _timeProvider.Advance(TimeSpan.FromSeconds(5));

        return revit.Connection.BackgroundProcessId != previousProcessId;
    }

    private static async Task KillAsync(int processId, CancellationToken cancellationToken)
    {
        using var process = Process.GetProcessById(processId);
        process.Kill();

        await process.WaitForExitAsync(cancellationToken);
    }
}
