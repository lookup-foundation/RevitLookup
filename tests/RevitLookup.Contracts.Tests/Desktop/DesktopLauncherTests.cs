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
using Microsoft.Extensions.Logging.Abstractions;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Desktop;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Processes;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.Testing.Folders;
using RevitLookup.Testing.Sessions;

namespace RevitLookup.Contracts.Tests.Desktop;

internal sealed class DesktopLauncherTests
{
    private readonly TestProductFolder _productFolder = new();
    private DesktopLauncher? _launcher;

    [After(Test)]
    public async Task DeleteProductFolderAsync()
    {
        using var process = TestProductFolder.FindProcess(_launcher?.ProcessId);
        await _productFolder.DeleteAsync(process);
    }

    [Test]
    public async Task StartAsync_RunningProcess_StartsNoOtherProcess(CancellationToken cancellationToken)
    {
        // Arrange
        using var launcher = CreateLauncher(DesktopExecutable.Path);

        // Act
        var isStarted = await launcher.StartAsync(cancellationToken);
        var firstProcessId = launcher.ProcessId;
        var isRunning = await launcher.StartAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isStarted).IsTrue();
            await Assert.That(isRunning).IsTrue();
            await Assert.That(launcher.ProcessId).IsEqualTo(firstProcessId);
        }
    }

    [Test]
    public async Task Dispose_RunningProcess_EndsProcess(CancellationToken cancellationToken)
    {
        // Arrange
        var launcher = CreateLauncher(DesktopExecutable.Path);
        await launcher.StartAsync(cancellationToken);
        using var process = Process.GetProcessById(launcher.ProcessId!.Value);

        // Act
        launcher.Dispose();

        // Assert
        await process.WaitForExitAsync(cancellationToken);
    }

    [Test]
    public async Task StartAsync_CrashedProcess_StartsAgainAndReportsThirdFailure(CancellationToken cancellationToken)
    {
        // Arrange
        using var launcher = CreateLauncher(DesktopExecutable.Path);
        var failure = ObserveFailure(launcher);

        // Act
        for (var crash = 1; crash <= RestartPolicy.FailureLimit; crash++)
        {
            await Assert.That(failure.IsCompleted).IsFalse().Because($"{crash - 1} failures are below the limit");
            await RestartAsync(launcher, cancellationToken);

            using var process = Process.GetProcessById(launcher.ProcessId!.Value);
            process.Kill();
        }

        // Assert
        await Assert.That(await failure.WaitAsync(cancellationToken)).IsTypeOf<InvalidOperationException>();
    }

    [Test]
    public async Task Disconnected_CrashedProcess_IsRaised(CancellationToken cancellationToken)
    {
        // Arrange
        using var launcher = CreateLauncher(DesktopExecutable.Path);
        var disconnection = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        launcher.Disconnected += (_, _) => disconnection.TrySetResult(launcher.IsConnected);
        await launcher.StartAsync(cancellationToken);
        var isRaisedBeforeCrash = disconnection.Task.IsCompleted;
        using var process = Process.GetProcessById(launcher.ProcessId!.Value);

        // Act
        process.Kill();
        var isConnected = await disconnection.Task.WaitAsync(cancellationToken);

        // Assert
        await Assert.That(isRaisedBeforeCrash).IsFalse();
        await Assert.That(isConnected).IsFalse();
    }

    [Test]
    public async Task StartAsync_MissingExecutable_ReportsThirdFailure(CancellationToken cancellationToken)
    {
        // Arrange
        using var launcher = CreateLauncher("RevitLookup.Missing");

        // Assert
        await AssertThirdFailureAsync<Exception>(launcher, cancellationToken);
    }

    [Test]
    public async Task StartAsync_MissingExecutableRequestedByPerson_ReportsEachFailureOnce(CancellationToken cancellationToken)
    {
        // Arrange
        using var launcher = CreateLauncher("RevitLookup.Missing");
        var reportCount = 0;
        launcher.Failed += (_, _) => reportCount++;

        for (var attempt = 1; attempt <= RestartPolicy.FailureLimit; attempt++)
        {
            // Act
            var isStarted = await launcher.StartAsync(isRequestedByPerson: true, cancellationToken);

            // Assert
            await Assert.That(isStarted).IsFalse();
            await Assert.That(reportCount).IsEqualTo(attempt);
        }
    }

    [Test]
    public async Task StartAsync_ProcessThatExits_ReportsExitCode(CancellationToken cancellationToken)
    {
        // Arrange
        using var launcher = CreateLauncher("dotnet");

        // Act
        var exception = await AssertThirdFailureAsync<InvalidOperationException>(launcher, cancellationToken);

        // Assert
        await Assert.That(exception.Message).Contains("exit code");
    }

    [Test]
    public async Task StartAsync_ProcessThatDoesNotConnect_ReportsTimeout(CancellationToken cancellationToken)
    {
        // Arrange
        using var launcher = CreateLauncher(DesktopExecutable.Path, connectTimeout: TimeSpan.FromMilliseconds(1));

        // Assert
        await AssertThirdFailureAsync<TimeoutException>(launcher, cancellationToken);
    }

    [Test]
    public async Task StartAsync_DifferentMajorVersion_ReportsFirstFailure(CancellationToken cancellationToken)
    {
        // Arrange
        var mismatch = new ContractException(new ProtocolMismatchError { ProtocolVersion = "2.0", ProductVersion = "2028.0.0" });
        using var launcher = CreateLauncher(DesktopExecutable.Path, new FakeSession { Failure = mismatch });
        var failure = ObserveFailure(launcher);

        // Act
        var isStarted = await launcher.StartAsync(cancellationToken);

        // Assert
        await Assert.That(isStarted).IsFalse();
        await Assert.That(await failure.WaitAsync(cancellationToken)).IsSameReferenceAs(mismatch);
    }

    private DesktopLauncher CreateLauncher(string executablePath, FakeSession? session = null, TimeSpan? connectTimeout = null)
    {
        _launcher = new DesktopLauncher(executablePath, () => new AddinContracts { Session = session ?? new FakeSession() }, TimeProvider.System, NullLogger.Instance)
        {
            ConnectTimeout = connectTimeout ?? TimeSpan.FromSeconds(30),
            EnvironmentVariables = new Dictionary<string, string> { [ProductFolderOptions.NameVariable] = _productFolder.Name }
        };

        return _launcher;
    }

    private static Task<Exception> ObserveFailure(DesktopLauncher launcher)
    {
        var failure = new TaskCompletionSource<Exception>(TaskCreationOptions.RunContinuationsAsynchronously);
        launcher.Failed += (_, eventArgs) => failure.TrySetResult(eventArgs.Exception);

        return failure.Task;
    }

    private static async Task RestartAsync(DesktopLauncher launcher, CancellationToken cancellationToken)
    {
        var previousProcessId = launcher.ProcessId;
        while (launcher.ProcessId == previousProcessId)
        {
            await Assert.That(await launcher.StartAsync(cancellationToken)).IsTrue();
        }
    }

    private static async Task<TException> AssertThirdFailureAsync<TException>(DesktopLauncher launcher, CancellationToken cancellationToken) where TException : Exception
    {
        var failure = ObserveFailure(launcher);

        for (var attempt = 1; attempt <= RestartPolicy.FailureLimit; attempt++)
        {
            await Assert.That(failure.IsCompleted).IsFalse().Because($"{attempt - 1} failures are below the limit");
            await Assert.That(await launcher.StartAsync(cancellationToken)).IsFalse();
        }

        return (await Assert.That(await failure.WaitAsync(cancellationToken)).IsAssignableTo<TException>())!;
    }
}
