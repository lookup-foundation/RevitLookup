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
using RevitLookup.Contracts.Updates;
using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.Contracts.Updates.Releases;
using RevitLookup.Desktop.Tests;
using RevitLookup.Playground.GitHub;
using RevitLookup.Playground.GitHub.Releases;
using RevitLookup.Playground.GitHub.Settings;
using RevitLookup.Playground.Revit.Updates;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Revit.Tests.Updates;

internal sealed class EmulatedUpdatesTests : IDisposable
{
    private readonly GitHubServer _server;
    private readonly DelayTimeProvider _timeProvider = new();
    private readonly EmulatedUpdates _updates;

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedUpdatesTests" /> class.
    /// </summary>
    public EmulatedUpdatesTests()
    {
        _server = GitHubServer.Start(_timeProvider);
        _updates = new EmulatedUpdates(revitVersion: 2027, GitHubReleases.Create(_server.Address), _timeProvider, NullLogger.Instance);
    }

    [Test]
    public async Task CheckAsync_NewVersion_OffersAndWithdrawsRelease(CancellationToken cancellationToken)
    {
        // Act
        var firstState = await WaitForStageAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = new GitHubSettings { HasNewVersion = true };
        await _updates.Contract.CheckAsync(cancellationToken);
        var offeredState = await WaitForStageAsync(UpdateStage.Available, cancellationToken);
        _server.Settings = new GitHubSettings();
        await _updates.Contract.CheckAsync(cancellationToken);
        var lastState = await WaitForStageAsync(UpdateStage.Latest, cancellationToken);

        // Assert
        await Assert.That(firstState.Releases!.Select(static release => release.Name)).IsEquivalentTo(["1.0.0", "0.9.0", "0.8.0", "0.7.0", "0.6.0"], CollectionOrdering.Matching);
        await Assert.That(offeredState.Releases!.Select(static release => release.Name)).IsEquivalentTo(["1.1.0", "1.0.0", "0.9.0", "0.8.0", "0.7.0", "0.6.0"], CollectionOrdering.Matching);
        await Assert.That(lastState.Releases!.Select(static release => release.Name)).IsEquivalentTo(["1.0.0", "0.9.0", "0.8.0", "0.7.0", "0.6.0"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task CheckAsync_VersionPublishedDuringDelay_OffersIt(CancellationToken cancellationToken)
    {
        // Arrange
        await WaitForStageAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = new GitHubSettings { Delay = TimeSpan.FromSeconds(5) };
        await _updates.Contract.CheckAsync(cancellationToken);

        // Act
        var stateDuringCheck = await _updates.Contract.GetStateAsync(cancellationToken);
        await WaitForDelayAsync(TimeSpan.FromSeconds(5), cancellationToken);
        _server.Settings = _server.Settings with { HasNewVersion = true };
        _timeProvider.Advance(TimeSpan.FromSeconds(5));
        var state = await WaitForStageAsync(UpdateStage.Available, cancellationToken);

        // Assert
        await Assert.That(stateDuringCheck.Stage).IsEqualTo(UpdateStage.Checking);
        await Assert.That(state.Release?.Version).IsEqualTo("1.1.0");
    }

    [Test]
    public async Task ClearCache_StoredReleases_AreLoadedAgain(CancellationToken cancellationToken)
    {
        // Arrange
        await WaitForStageAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = new GitHubSettings { Delay = TimeSpan.FromSeconds(5) };

        // Act
        _updates.ClearCache();
        var stateDuringCheck = await _updates.Contract.GetStateAsync(cancellationToken);
        await WaitForDelayAsync(TimeSpan.FromSeconds(5), cancellationToken);
        _timeProvider.Advance(TimeSpan.FromSeconds(5));
        var state = await WaitForStageAsync(UpdateStage.Latest, cancellationToken);

        // Assert
        await Assert.That(stateDuringCheck).IsEqualTo(new UpdateState { Stage = UpdateStage.Checking });
        await Assert.That(state.Releases).IsNotNull().And.IsNotEmpty();
    }

    [Test]
    public async Task InstalledProduct_EarlierVersionAfterUpdate_IsLoadedAtRestartAndOffersUpdate(CancellationToken cancellationToken)
    {
        // Arrange
        await RequestInstallationAsync(cancellationToken);
        _updates.Restart(revitVersion: 2027);
        await WaitForStageAsync(UpdateStage.Latest, cancellationToken);

        // Act
        _updates.InstalledProduct = _updates.InstalledProduct with { Version = ReleaseCatalog.FirstVersion };
        var loadedVersionBeforeRestart = _updates.LoadedVersion;
        var stateBeforeRestart = await _updates.Contract.GetStateAsync(cancellationToken);
        _updates.Restart(revitVersion: 2027);
        var state = await WaitForStageAsync(UpdateStage.Available, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(loadedVersionBeforeRestart).IsEqualTo(ReleaseCatalog.NewVersion);
            await Assert.That(stateBeforeRestart.Stage).IsEqualTo(UpdateStage.Latest);
            await Assert.That(_updates.LoadedVersion).IsEqualTo(ReleaseCatalog.FirstVersion);
            await Assert.That(state.Release?.Version).IsEqualTo("1.1.0");
        }
    }

    [Test]
    public async Task Restart_RequestedInstallation_InstallsUpdate(CancellationToken cancellationToken)
    {
        // Arrange
        await RequestInstallationAsync(cancellationToken);
        var versionBefore = $"{_updates.InstalledProduct.Version}";

        // Act
        _updates.Restart(revitVersion: 2027);
        await WaitForStageAsync(UpdateStage.Latest, cancellationToken);

        // Assert
        await Assert.That(versionBefore).IsEqualTo("1.0.0");
        await Assert.That($"{_updates.InstalledProduct.Version}").IsEqualTo("1.1.0");
    }

    [Test]
    public async Task Restart_WithoutRequest_PreservesVersion(CancellationToken cancellationToken)
    {
        // Arrange
        await OfferUpdateAsync(cancellationToken);
        await _updates.Contract.DownloadAsync(cancellationToken);
        await WaitForStageAsync(UpdateStage.Ready, cancellationToken);

        // Act
        _updates.Restart(revitVersion: 2027);
        await WaitForStageAsync(UpdateStage.Ready, cancellationToken);

        // Assert
        await Assert.That($"{_updates.InstalledProduct.Version}").IsEqualTo("1.0.0");
    }

    [Test]
    public async Task Restart_OtherRevitVersion_HasSeparateInstallation(CancellationToken cancellationToken)
    {
        // Arrange
        await RequestInstallationAsync(cancellationToken);

        // Act
        _updates.Restart(revitVersion: 2026);
        var state = await WaitForStageAsync(UpdateStage.Available, cancellationToken);
        var otherVersion = $"{_updates.InstalledProduct.Version}";
        _updates.Restart(revitVersion: 2027);

        // Assert
        await Assert.That(state.Release?.Version).IsEqualTo("1.1.0");
        await Assert.That(otherVersion).IsEqualTo("1.0.0");
        await Assert.That($"{_updates.InstalledProduct.Version}").IsEqualTo("1.1.0");
    }

    [Test]
    public async Task Restart_LongInstallation_IsInstallingUntilItsEnd(CancellationToken cancellationToken)
    {
        // Arrange
        await RequestInstallationAsync(cancellationToken);
        _updates.InstallationTime = TimeSpan.FromSeconds(5);

        // Act
        _updates.Restart(revitVersion: 2027);
        await WaitForStageAsync(UpdateStage.Installing, cancellationToken);
        _timeProvider.Advance(TimeSpan.FromSeconds(5));
        var state = await WaitForStageAsync(UpdateStage.Latest, cancellationToken);

        // Assert
        await Assert.That(state.Release?.Version).IsEqualTo("1.1.0");
        await Assert.That(_updates.LoadedVersion).IsEqualTo(ReleaseCatalog.FirstVersion).Because("Revit opened before the end of the installation");
    }

    [Test]
    [Arguments(ResponseError.Connection, UpdateFailureCause.Connection)]
    [Arguments(ResponseError.RequestLimit, UpdateFailureCause.RequestLimit)]
    [Arguments(ResponseError.ServerError, UpdateFailureCause.Server)]
    public async Task CheckAsync_ResponseError_ReportsCauseWithStoredReleases(ResponseError error, UpdateFailureCause expectedCause, CancellationToken cancellationToken)
    {
        // Arrange
        var stateBefore = await WaitForStageAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = new GitHubSettings { Error = error };

        // Act
        await _updates.Contract.CheckAsync(cancellationToken);
        var state = await WaitForStageAsync(UpdateStage.Failed, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(state.Failure?.Step).IsEqualTo(UpdateStep.Check);
            await Assert.That(state.Failure?.Cause).IsEqualTo(expectedCause);
            await Assert.That(state.Releases!).IsEquivalentTo(stateBefore.Releases!, CollectionOrdering.Matching);
            await Assert.That(state.CheckedAt).IsEqualTo(stateBefore.CheckedAt);
        }
    }

    [Test]
    [Arguments(ResponseError.Connection, InstallationError.None, UpdateFailureCause.Connection)]
    [Arguments(ResponseError.DamagedFile, InstallationError.None, UpdateFailureCause.DamagedFile)]
    [Arguments(ResponseError.None, InstallationError.OtherPublisher, UpdateFailureCause.Signature)]
    public async Task DownloadAsync_Error_ReportsCause(ResponseError responseError, InstallationError installationError, UpdateFailureCause expectedCause, CancellationToken cancellationToken)
    {
        // Arrange
        await OfferUpdateAsync(cancellationToken);
        _server.Settings = _server.Settings with { Error = responseError };
        _updates.InstallationError = installationError;

        // Act
        await _updates.Contract.DownloadAsync(cancellationToken);
        var state = await WaitForStageAsync(UpdateStage.Failed, cancellationToken);

        // Assert
        await Assert.That(state.Failure?.Step).IsEqualTo(UpdateStep.Download);
        await Assert.That(state.Failure?.Cause).IsEqualTo(expectedCause);
    }

    [Test]
    [Arguments(InstallationError.AdministratorRights, UpdateFailureCause.AdministratorRights)]
    [Arguments(InstallationError.WindowsInstaller, UpdateFailureCause.Installer)]
    public async Task InstallationError_Restart_ReportsCauseInNextRevit(InstallationError error, UpdateFailureCause expectedCause, CancellationToken cancellationToken)
    {
        // Arrange
        await RequestInstallationAsync(cancellationToken);
        _updates.InstallationError = error;

        // Act
        _updates.Restart(revitVersion: 2027);
        var state = await WaitForStageAsync(UpdateStage.Failed, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(state.Failure?.Step).IsEqualTo(UpdateStep.Installation);
            await Assert.That(state.Failure?.Cause).IsEqualTo(expectedCause);
            await Assert.That(state.Failure?.CanRetry).IsTrue();
            await Assert.That($"{_updates.InstalledProduct.Version}").IsEqualTo("1.0.0");
        }
    }

    [Test]
    public async Task InstalledProduct_Bundle_OffersNoInstaller(CancellationToken cancellationToken)
    {
        // Arrange
        await WaitForStageAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = new GitHubSettings { HasNewVersion = true };
        _updates.InstalledProduct = _updates.InstalledProduct with { Kind = InstallationKind.Bundle };

        // Act
        _updates.Restart(revitVersion: 2027);
        var state = await WaitForStageAsync(UpdateStage.Available, cancellationToken);

        // Assert
        await Assert.That(state.Release?.PageUrl).IsNotNull();
        await Assert.That(state.Release?.DownloadUrl).IsNull();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _updates.Dispose();
        _server.Dispose();
    }

    private async Task OfferUpdateAsync(CancellationToken cancellationToken)
    {
        // A running check ignores the next one
        await WaitForStageAsync(UpdateStage.Latest, cancellationToken);
        _server.Settings = new GitHubSettings { HasNewVersion = true };
        await _updates.Contract.CheckAsync(cancellationToken);
        await WaitForStageAsync(UpdateStage.Available, cancellationToken);
    }

    private async Task RequestInstallationAsync(CancellationToken cancellationToken)
    {
        await OfferUpdateAsync(cancellationToken);
        await _updates.Contract.DownloadAsync(cancellationToken);
        await WaitForStageAsync(UpdateStage.Ready, cancellationToken);
        await _updates.Contract.InstallAsync(cancellationToken);
    }

    private async Task WaitForDelayAsync(TimeSpan delay, CancellationToken cancellationToken)
    {
        // The check starts the delay on another thread, and its timeout uses the same clock
        while (!_timeProvider.HasStarted(delay))
        {
            await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
        }
    }

    private async Task<UpdateState> WaitForStageAsync(UpdateStage stage, CancellationToken cancellationToken)
    {
        while (true)
        {
            var state = await _updates.Contract.GetStateAsync(cancellationToken);
            if (state.Stage == stage)
            {
                return state;
            }

            if (state.Stage is UpdateStage.Failed)
            {
                throw new InvalidOperationException($"The update failed: {state.Failure}");
            }

            await Task.Delay(TimeSpan.FromMilliseconds(5), cancellationToken);
        }
    }
}
