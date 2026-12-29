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
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Cli.Background;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Pipes;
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
        await TestTable.WaitAsync(() => IsRestarted(revit, firstProcessId), cancellationToken);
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
        var logger = new RecordingLogger();
        var revitVersion = TestTable.CreateVersion();
        using var stop = new CancellationTokenSource();
        using var revit = new TestRevit(revitVersion, processId: 100, "RevitLookup.Missing", _timeProvider, logger);

        // Act
        await TestTable.WaitAsync(() =>
        {
            _timeProvider.Advance(TimeSpan.FromSeconds(5));

            return logger.Levels.Contains(LogLevel.Error);
        }, cancellationToken);

        var process = new Thread(() => BackgroundProcess.Run(revitVersion, new SessionTable(), updates: null, TimeProvider.System, NullLogger.Instance, stop.Token));
        process.Start();
        await TestTable.WaitForSessionsAsync(revitVersion, sessions =>
        {
            _timeProvider.Advance(TimeSpan.FromSeconds(5));

            return sessions.Count == 1;
        }, cancellationToken);

        // Assert
        await Assert.That(logger.Levels).IsEquivalentTo([LogLevel.Warning, LogLevel.Warning, LogLevel.Warning, LogLevel.Error], CollectionOrdering.Matching);
        await stop.CancelAsync();
        process.Join();
    }

    [Test]
    public async Task Run_DifferentMajorVersion_Ends(CancellationToken cancellationToken)
    {
        // Arrange
        var revitVersion = TestTable.CreateVersion();
        var logger = new RecordingLogger();
        using var instance = BackgroundInstance.Acquire(BackgroundPipe.CreateName(revitVersion), TimeSpan.Zero);
        await using var pipe = PipeServer.Create(BackgroundPipe.CreateName(revitVersion));
        using var revit = new TestRevit(revitVersion, processId: 100, CliExecutable.Path, _timeProvider, logger);

        // Act
        await pipe.WaitForConnectionAsync(cancellationToken);
        using var server = TableServer.Open(pipe, static _ => new NewerTable(), updates: null, NullLogger.Instance);
        await revit.Completion.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(logger.Levels).IsEquivalentTo([LogLevel.Error]);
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

        // The clock of the test moves faster than a process ends, and three failed connections to it stop the restarts
        await process.WaitForExitAsync(cancellationToken);
    }

    /// <summary>
    ///     Represents the table of a background process with the next major version of the protocol.
    /// </summary>
    private sealed class NewerTable : ISessionTable
    {
        /// <inheritdoc />
        public Task RegisterAsync(RegisterSessionRequest request, CancellationToken cancellationToken)
        {
            throw new ContractException(new ProtocolMismatchError { ProtocolVersion = "2.0", ProductVersion = "2028.0.0" });
        }

        /// <inheritdoc />
        public Task<ListSessionsResult> ListAsync(ListSessionsRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }

        /// <inheritdoc />
        public Task ConnectAsync(ConnectSessionRequest request, CancellationToken cancellationToken)
        {
            throw new NotSupportedException();
        }
    }
}
