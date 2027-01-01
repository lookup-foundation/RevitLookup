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
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Cli.Background;
using RevitLookup.Contracts.Updates;
using RevitLookup.Ipc.Background;
using RevitLookup.Ipc.Updates;
using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.GitHub.Releases;
using RevitLookup.Playground.GitHub.Settings;
using RevitLookup.Testing.Timing;
using RevitLookup.Updates;
using RevitLookup.Updates.Installation;
using RevitLookup.Updates.Releases;
using RevitLookup.Updates.Signatures;

namespace RevitLookup.Cli.Tests.Background;

internal sealed class BackgroundUpdateTests : ISignatureVerifier, IRevitProcesses, IUpdater, IAsyncDisposable
{
    private readonly TaskCompletionSource _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("RevitLookup.Tests.");
    private GitHubServer _server = null!;
    private int _startCount;

    [Before(Test)]
    public async Task StartServerAsync(CancellationToken cancellationToken)
    {
        _server = await GitHubServer.StartAsync(cancellationToken);
        _server.Settings = new GitHubSettings { HasNewVersion = true };
    }

    [Test]
    public async Task Run_FirstRegistration_ReportsUpdateToAddin(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry(CreateService());

        // Act
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var state = await WaitForStageAsync(revit.Connection.Updates, UpdateStage.Available, cancellationToken);

        // Assert
        await Assert.That(state.Release!.Version).IsEqualTo("1.1.0");
    }

    [Test]
    public async Task Run_RequestedInstallation_InstallsOnceAfterClosedWindows(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry(CreateService());
        var firstRevit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var updates = firstRevit.Connection.Updates;
        var firstSearch = await WaitForStageAsync(updates, UpdateStage.Available, cancellationToken);

        var secondRevit = await registry.OpenRevitAsync(processId: 200, cancellationToken);
        await WaitForStageAsync(updates, UpdateStage.Available, cancellationToken, firstSearch.CheckedAt);
        await updates.DownloadAsync(cancellationToken);
        await WaitForStageAsync(updates, UpdateStage.Ready, cancellationToken);
        await updates.InstallAsync(cancellationToken);
        await secondRevit.Connection.Updates.InstallAsync(cancellationToken);
        var secondState = await WaitForStageAsync(secondRevit.Connection.Updates, UpdateStage.Waiting, cancellationToken);

        // Act
        firstRevit.Dispose();
        secondRevit.Dispose();
        await TestRegistry.WaitForSessionsAsync(registry.RevitVersion, static sessions => sessions.Count == 0, cancellationToken);
        var isEndedDuringWait = registry.EndsWithin(TimeSpan.FromMinutes(10));
        var startCountDuringWait = _startCount;
        _exit.SetResult();
        await Polling.WaitUntilAsync(() => !registry.IsRunning, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(secondState.Release!.Version).IsEqualTo("1.1.0");
            await Assert.That(isEndedDuringWait).IsFalse().Because("the background process waits for the end of Revit without a window");
            await Assert.That(startCountDuringWait).IsEqualTo(0);
            await Assert.That(_startCount).IsEqualTo(1);
        }
    }

    [Test]
    public async Task Run_RejectedInstallationAfterLastConnection_EndsAfterFiveMinutes(CancellationToken cancellationToken)
    {
        // Arrange
        using var registry = new TestRegistry(CreateService());
        var revit = await registry.OpenRevitAsync(processId: 100, cancellationToken);
        var updates = revit.Connection.Updates;
        await WaitForStageAsync(updates, UpdateStage.Available, cancellationToken);
        await updates.DownloadAsync(cancellationToken);
        await WaitForStageAsync(updates, UpdateStage.Ready, cancellationToken);
        await updates.InstallAsync(cancellationToken);
        await WaitForStageAsync(updates, UpdateStage.Waiting, cancellationToken);
        revit.Dispose();
        await TestRegistry.WaitForSessionsAsync(registry.RevitVersion, static sessions => sessions.Count == 0, cancellationToken);
        var isEndedDuringWait = registry.EndsWithin(TimeSpan.FromMinutes(10));
        var packagePath = Directory.EnumerateFiles(_folder.FullName, "*.msi", SearchOption.AllDirectories).Single();

        // Act
        await File.WriteAllTextAsync(packagePath, "Damaged", cancellationToken);
        _exit.SetResult();
        await Polling.WaitUntilAsync(() => registry.EndsWithin(TimeSpan.FromMinutes(5)), cancellationToken);

        // Assert
        await Assert.That(isEndedDuringWait).IsFalse();
        await Assert.That(_startCount).IsEqualTo(0);
    }

    [Test]
    public async Task Register_RunningInstallation_StartsNoBackgroundProcess(CancellationToken cancellationToken)
    {
        // Arrange
        var revitVersion = TestRegistry.CreateVersion();
        using var installation = UpdateInstallation.TryBegin(revitVersion);
        using var revit = new RegisteredRevit(revitVersion, processId: 100, CliExecutable.Path, new FakeTimeProvider(), NullLogger.Instance);

        // Act
        var state = await WaitForStageAsync(revit.Connection.Updates, UpdateStage.Installing, cancellationToken);

        // Assert
        await Assert.That(state.Failure).IsNull();
        await Assert.That(revit.Connection.BackgroundProcessId).IsNull();
        await Assert.That(BackgroundInstance.Exists(BackgroundPipeName.Create(revitVersion))).IsFalse();
    }

    /// <inheritdoc />
    public bool IsSignedByPublisher(string path)
    {
        return true;
    }

    /// <inheritdoc />
    public Task WaitForExitAsync(CancellationToken cancellationToken)
    {
        return _exit.Task.WaitAsync(cancellationToken);
    }

    /// <inheritdoc />
    public void Start(string packagePath, string sha256)
    {
        Interlocked.Increment(ref _startCount);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        await _server.DisposeAsync();
        _folder.Delete(recursive: true);
    }

    private UpdateService CreateService()
    {
        return new UpdateService(new InstalledProduct(ReleaseCatalog.FirstVersion, InstallationKind.SingleUser), new UpdateStore(_folder.FullName, NullLogger.Instance), new GitHubReleases(new HttpClient { BaseAddress = _server.Address }), this, this, this, TimeProvider.System, NullLogger<UpdateService>.Instance);
    }

    private static async Task<UpdateState> WaitForStageAsync(IUpdates updates, UpdateStage stage, CancellationToken cancellationToken, DateTimeOffset? checkedAfter = null)
    {
        var reached = new TaskCompletionSource<UpdateState>(TaskCreationOptions.RunContinuationsAsynchronously);
        updates.StateChanged += OnStateChanged;

        try
        {
            OnStateChanged(updates, await updates.GetStateAsync(cancellationToken));

            return await reached.Task.WaitAsync(cancellationToken);
        }
        finally
        {
            updates.StateChanged -= OnStateChanged;
        }

        void OnStateChanged(object? sender, UpdateState state)
        {
            if (state.Stage == stage && (checkedAfter is null || state.CheckedAt > checkedAfter))
            {
                reached.TrySetResult(state);
            }
            else if (state.Stage is UpdateStage.Failed)
            {
                reached.TrySetException(new InvalidOperationException($"The update failed: {state.Failure}"));
            }
        }
    }
}
