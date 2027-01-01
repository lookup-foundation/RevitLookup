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

using System.ComponentModel;
using System.Net;
using System.Runtime.Versioning;
using System.Security.Cryptography;
using RevitLookup.Contracts.Updates;
using RevitLookup.Updates.Installation;
using RevitLookup.Updates.Releases;
using TUnit.Assertions.Enums;
using TUnit.Core.Enums;

namespace RevitLookup.Updates.Tests;

internal sealed class UpdateServiceTests
{
    [Test]
    public async Task Check_LaterRelease_ReportsVersionAndNotes(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();

        var firstState = await update.Service.GetStateAsync(cancellationToken);

        // Act
        var state = await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(firstState.Stage).IsEqualTo(UpdateStage.Checking);
            await Assert.That(state.Release!.Version).IsEqualTo("2027.1.0");
            await Assert.That(state.Release.Notes).IsEqualTo("The notes of 2027.1.0");
            await Assert.That(state.Release.PublishedAt).IsEqualTo(FakeReleaseSource.PublicationTime);
            await Assert.That(state.CheckedAt).IsEqualTo(update.TimeProvider.GetUtcNow());
        }
    }

    [Test]
    [Arguments("RevitLookup-2027.0.4-SingleUser.msi")]
    [Arguments("RevitLookup-2027.0.3-SingleUser.msi")]
    [Arguments("RevitLookup-2026.2.0-SingleUser.msi")]
    public async Task Check_NoLaterRelease_ReportsLatestVersion(string fileName, CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        update.Releases.Pages = [[FakeReleaseSource.CreateRelease("2027.0.4", fileName)]];

        // Act
        var state = await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Latest, cancellationToken);

        // Assert
        await Assert.That(state.Failure).IsNull();
    }

    [Test]
    [Arguments("2027.1.0", UpdateStage.Latest)]
    [Arguments("2027.0.4", UpdateStage.Available)]
    public async Task Check_WithoutConnectionAfterRestart_ReportsStoredReleases(string installedVersion, UpdateStage stage, CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        update.Releases.Pages = [[FakeReleaseSource.CreateRelease("2027.1.0", TestUpdate.PackageName), FakeReleaseSource.CreateRelease("2027.0.4", "RevitLookup-2027.0.4-SingleUser.msi")]];
        ReleaseVersion.TryParse(installedVersion, out var version);
        update.InstalledVersion = version;
        await update.RestartAsync();
        var stateBefore = await update.RunAsync(service => service.CheckAsync(cancellationToken), stage, cancellationToken);
        update.Releases.Failure = new HttpRequestException("The network is unreachable.");
        await update.RestartAsync();

        // Act
        var firstState = await update.Service.GetStateAsync(cancellationToken);
        var state = await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Failed, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(state.Releases!.Select(static release => release.Name)).IsEquivalentTo(["2027.1.0", "2027.0.4"], CollectionOrdering.Matching);
            await Assert.That(state.Releases!).IsEquivalentTo(stateBefore.Releases!, CollectionOrdering.Matching);
            await Assert.That(firstState.Stage).IsEqualTo(UpdateStage.Checking);
            await Assert.That(firstState.Releases!).IsEquivalentTo(stateBefore.Releases!, CollectionOrdering.Matching).Because("the window shows the releases before the response");
        }
    }

    [Test]
    [Arguments(null, UpdateFailureCause.Connection, null)]
    [Arguments(HttpStatusCode.Forbidden, UpdateFailureCause.RequestLimit, null)]
    [Arguments(HttpStatusCode.TooManyRequests, UpdateFailureCause.RequestLimit, null)]
    [Arguments(HttpStatusCode.ServiceUnavailable, UpdateFailureCause.Server, 503)]
    public async Task Check_FailedRequest_ReportsCause(HttpStatusCode? statusCode, UpdateFailureCause cause, int? code, CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        update.Releases.Failure = new HttpRequestException("The request failed.", inner: null, statusCode);

        // Act
        var state = await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Failed, cancellationToken);

        // Assert
        await Assert.That(state.Failure).IsEqualTo(new UpdateFailure { Step = UpdateStep.Check, Cause = cause, Code = code, CanRetry = true });
        await Assert.That(state.CheckedAt).IsNull().Because("only a successful search has a time");
    }

    [Test]
    public async Task Check_WithoutConnectionAfterDownload_OffersVerifiedInstaller(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await update.DownloadAsync(cancellationToken);
        update.Releases.Failure = new HttpRequestException("The network is unreachable.");
        await update.RestartAsync();

        // Act
        var state = await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Ready, cancellationToken);

        // Assert
        await Assert.That(state.Release!.Version).IsEqualTo("2027.1.0");
    }

    [Test]
    public async Task Check_LaterReleaseAfterDownload_DeletesPreviousInstaller(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await update.DownloadAsync(cancellationToken);
        update.Releases.Pages = [[FakeReleaseSource.CreateRelease("2027.2.0", "RevitLookup-2027.2.0-SingleUser.msi")]];

        // Act
        var state = await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);

        // Assert
        await Assert.That(state.Release!.Version).IsEqualTo("2027.2.0");
        await Assert.That(update.FileNames).DoesNotContain(TestUpdate.PackageName);
    }

    [Test]
    public async Task Check_WithdrawnReleaseAfterDownload_DeletesInstaller(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await update.DownloadAsync(cancellationToken);
        update.Releases.Pages = [[FakeReleaseSource.CreateRelease("2027.0.4", "RevitLookup-2027.0.4-SingleUser.msi")]];

        // Act
        await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Latest, cancellationToken);

        // Assert
        await Assert.That(update.FileNames).DoesNotContain(TestUpdate.PackageName);
    }

    [Test]
    [RunOn(OS.Linux)]
    [SupportedOSPlatform("linux")]
    public async Task Check_InaccessibleFolder_OffersUpdate(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        var folder = Directory.CreateDirectory(update.Store.Folder);
        folder.UnixFileMode = UnixFileMode.None;

        // Act
        var state = await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);
        folder.UnixFileMode = UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute;

        // Assert
        await Assert.That(state.Release!.Version).IsEqualTo("2027.1.0");
    }

    [Test]
    public async Task Download_AvailableUpdate_ReportsProgressAndWritesInstaller(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);
        var sizes = new List<long?>();
        update.Service.StateChanged += (_, state) => sizes.Add(state.DownloadedBytes);

        // Act
        await update.RunAsync(service => service.DownloadAsync(cancellationToken), UpdateStage.Ready, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(await File.ReadAllBytesAsync(update.PackagePath, cancellationToken)).IsEquivalentTo(FakeReleaseSource.Content);
            await Assert.That(sizes[0]).IsEqualTo(0);
            await Assert.That(sizes).Contains(FakeReleaseSource.Content.Length);
        }
    }

    [Test]
    public async Task Download_CanceledDownload_DeletesPartialFile(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await using var stream = new EndlessStream();
        update.Releases.OpenContent = () => stream;
        await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);
        await update.RunAsync(service => service.DownloadAsync(cancellationToken), UpdateStage.Downloading, cancellationToken);
        await stream.Started.WaitAsync(cancellationToken);

        // Act
        var state = await update.RunAsync(service => service.CancelAsync(cancellationToken), UpdateStage.Available, cancellationToken);

        // Assert
        await Assert.That(state.Failure).IsNull();
        await Assert.That(update.FileNames.Where(static name => name.Contains(".msi", StringComparison.Ordinal))).IsEmpty();
    }

    [Test]
    public async Task Download_SlowDownload_ReportsConnectionAfterThirtyMinutes(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await using var stream = new EndlessStream();
        update.Releases.OpenContent = () => stream;
        await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);
        await update.RunAsync(service => service.DownloadAsync(cancellationToken), UpdateStage.Downloading, cancellationToken);
        await stream.Started.WaitAsync(cancellationToken);

        // Act
        var state = await update.RunAsync(_ =>
        {
            update.TimeProvider.Advance(TimeSpan.FromMinutes(30));

            return Task.CompletedTask;
        }, UpdateStage.Failed, cancellationToken);

        // Assert
        await Assert.That(state.Failure!.Cause).IsEqualTo(UpdateFailureCause.Connection);
    }

    [Test]
    public async Task Download_DifferentContent_ReportsDamagedFileAndDownloadsAgain(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        update.Releases.OpenContent = static () => new MemoryStream(new byte[FakeReleaseSource.Content.Length]);
        await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);

        // Act
        var failedState = await update.RunAsync(service => service.DownloadAsync(cancellationToken), UpdateStage.Failed, cancellationToken);
        var fileNames = update.FileNames.ToArray();
        update.Releases.OpenContent = static () => new MemoryStream(FakeReleaseSource.Content);
        await update.RunAsync(service => service.DownloadAsync(cancellationToken), UpdateStage.Ready, cancellationToken);

        // Assert
        await Assert.That(failedState.Failure).IsEqualTo(new UpdateFailure { Step = UpdateStep.Download, Cause = UpdateFailureCause.DamagedFile, CanRetry = true });
        await Assert.That(fileNames).DoesNotContain(TestUpdate.PackageName);
    }

    [Test]
    public async Task Download_OtherPublisher_DeletesInstaller(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate { IsSigned = false };
        await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);

        // Act
        var state = await update.RunAsync(service => service.DownloadAsync(cancellationToken), UpdateStage.Failed, cancellationToken);

        // Assert
        await Assert.That(state.Failure!.Cause).IsEqualTo(UpdateFailureCause.Signature);
        await Assert.That(update.FileNames).DoesNotContain(TestUpdate.PackageName);
    }

    [Test]
    public async Task Download_FailedSignatureCheck_ReportsFailureAndChecksAgain(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        update.SignatureFailure = new CryptographicException("The catalog of signatures is unavailable.");
        await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);

        // Act
        var state = await update.RunAsync(service => service.DownloadAsync(cancellationToken), UpdateStage.Failed, cancellationToken);
        await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Ready, cancellationToken);

        // Assert
        await Assert.That(state.Failure).IsEqualTo(new UpdateFailure { Step = UpdateStep.Download, Cause = UpdateFailureCause.Storage, CanRetry = true });
        await Assert.That(update.Logger.Collector.GetSnapshot().Select(static entry => entry.Exception)).Contains(update.SignatureFailure);
    }

    [Test]
    public async Task Check_DownloadedInstaller_IsUsedAgain(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await update.DownloadAsync(cancellationToken);
        await update.RestartAsync();

        // Act
        await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Ready, cancellationToken);

        // Assert
        await Assert.That(update.Releases.DownloadCount).IsEqualTo(1);
    }

    [Test]
    public async Task Check_DamagedInstaller_OffersDownload(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await update.DownloadAsync(cancellationToken);
        await File.WriteAllTextAsync(update.PackagePath, "Damaged", cancellationToken);
        await update.RestartAsync();

        // Act
        var state = await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);

        // Assert
        await Assert.That(state.Failure).IsNull();
    }

    [Test]
    public async Task Install_OpenRevit_StartsUpdaterOnceAfterRevitCloses(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await update.DownloadAsync(cancellationToken);
        await update.RequestInstallationAsync(cancellationToken);
        await update.Service.InstallAsync(cancellationToken);
        var installationsBefore = update.StartedInstallations.Count;

        // Act
        await update.RunAsync(_ =>
        {
            update.CloseRevit();

            return Task.CompletedTask;
        }, UpdateStage.Installing, cancellationToken);

        await WaitForInstallationStartAsync(update, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(installationsBefore).IsEqualTo(0);
            await Assert.That(update.StartedInstallations.Select(static installation => installation.PackagePath)).IsEquivalentTo([update.PackagePath]);
        }
    }

    [Test]
    public async Task Install_CanceledWait_ReturnsToReady(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await update.DownloadAsync(cancellationToken);
        await update.RequestInstallationAsync(cancellationToken);

        // Act
        await update.RunAsync(service => service.CancelAsync(cancellationToken), UpdateStage.Ready, cancellationToken);
        update.CloseRevit();

        // Assert
        await Assert.That(update.StartedInstallations).IsEmpty();
        await Assert.That(update.Store.ReadRecord().IsInstallationRequested).IsFalse();
    }

    [Test]
    public async Task Install_FileChangedDuringWait_DeletesItAndOffersDownload(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await update.DownloadAsync(cancellationToken);
        await update.RequestInstallationAsync(cancellationToken);
        await File.WriteAllTextAsync(update.PackagePath, "Damaged", cancellationToken);

        // Act
        var state = await update.RunAsync(_ =>
        {
            update.CloseRevit();

            return Task.CompletedTask;
        }, UpdateStage.Failed, cancellationToken);

        // Assert
        await Assert.That(state.Failure).IsEqualTo(new UpdateFailure { Step = UpdateStep.Download, Cause = UpdateFailureCause.DamagedFile, CanRetry = true });
        await Assert.That(update.StartedInstallations).IsEmpty();
        await Assert.That(update.FileNames).DoesNotContain(TestUpdate.PackageName);
        await Assert.That(update.Store.ReadRecord().IsInstallationRequested).IsFalse().Because("a person downloads the installer again first");
    }

    [Test]
    public async Task Install_RejectedUpdater_ReportsCause(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        update.StartFailure = new Win32Exception(5);
        await update.DownloadAsync(cancellationToken);
        update.CloseRevit();

        // Act
        var state = await update.RunAsync(service => service.InstallAsync(cancellationToken), UpdateStage.Failed, cancellationToken);

        // Assert
        await Assert.That(state.Failure).IsEqualTo(new UpdateFailure { Step = UpdateStep.Installation, Cause = UpdateFailureCause.Installer, CanRetry = true });
        await Assert.That(update.Service.InstallationStarted.IsCancellationRequested).IsFalse();
    }

    [Test]
    public async Task Start_RequestedInstallation_ContinuesWait(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await update.DownloadAsync(cancellationToken);
        await update.RequestInstallationAsync(cancellationToken);

        // Act
        await update.RestartAsync();
        await update.Service.CheckAsync(cancellationToken);
        var state = await update.Service.GetStateAsync(cancellationToken);

        // Assert
        await Assert.That(state.Stage).IsEqualTo(UpdateStage.Waiting).Because("the search of the next Revit doesn't cancel the request");
    }

    /// <remarks>Windows Installer returns 3010 if it replaces the running launcher of the command line.</remarks>
    [Test]
    [Arguments(0, false)]
    [Arguments(3010, true)]
    public async Task Start_InstalledVersion_EndsUpdate(int exitCode, bool isPostponed, CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await StartInstallationAsync(update, cancellationToken);
        update.InstalledVersion = new ReleaseVersion(2027, 1, 0, IsPreview: false);
        update.Store.WriteResult(new InstallationResult { ExitCode = exitCode, IsPostponed = isPostponed });

        // Act
        await update.RestartAsync();
        var fileNames = update.FileNames.ToArray();
        var state = await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Latest, cancellationToken);

        // Assert
        await Assert.That(state.Release!.Version).IsEqualTo("2027.1.0");
        await Assert.That(update.Store.ReadRecord().IsInstallationRequested).IsFalse();
        await Assert.That(fileNames).IsEquivalentTo(["update.json"]);
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task Start_EarlierVersionInstalledByHandAfterUpdate_OffersUpdateAgain(bool isUpdateStarted, CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await StartInstallationAsync(update, cancellationToken);
        update.Store.WriteResult(new InstallationResult { ExitCode = 0 });
        if (isUpdateStarted)
        {
            update.InstalledVersion = new ReleaseVersion(2027, 1, 0, IsPreview: false);
            await update.RestartAsync();
            await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Latest, cancellationToken);
        }

        // Act
        update.InstalledVersion = new ReleaseVersion(2027, 0, 4, IsPreview: false);
        await update.RestartAsync();
        var state = await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);

        // Assert
        await Assert.That(state.Release!.Version).IsEqualTo("2027.1.0");
        await Assert.That(state.Failure).IsNull();
        await Assert.That(update.Store.ReadRecord().FailureCount).IsEqualTo(0);
    }

    [Test]
    public async Task Start_PostponedInstallation_ContinuesWaitWithoutFailure(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await StartInstallationAsync(update, cancellationToken);
        update.Store.WriteResult(new InstallationResult { ExitCode = 1618, IsPostponed = true });

        // Act
        await update.RestartAsync();
        await update.RestartAsync();
        var state = await update.Service.GetStateAsync(cancellationToken);

        // Assert
        await Assert.That(state.Stage).IsEqualTo(UpdateStage.Waiting);
        await Assert.That(update.Store.ReadRecord().FailureCount).IsEqualTo(0);
    }

    [Test]
    public async Task Start_DeclinedAdministratorRights_OffersInstallationAgain(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await StartInstallationAsync(update, cancellationToken);
        update.Store.WriteResult(new InstallationResult { ExitCode = 1602, IsDeclined = true });

        // Act
        await update.RestartAsync();
        var state = await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Failed, cancellationToken);
        var failureCount = update.Store.ReadRecord().FailureCount;
        await update.RequestInstallationAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(state.Failure).IsEqualTo(new UpdateFailure { Step = UpdateStep.Installation, Cause = UpdateFailureCause.AdministratorRights, CanRetry = true });
            await Assert.That(failureCount).IsEqualTo(1);
            await Assert.That(update.Releases.DownloadCount).IsEqualTo(1);
        }
    }

    [Test]
    public async Task Start_ThreeFailedInstallations_OffersOnlyLink(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        var failures = new List<UpdateFailure>();

        // Act
        await StartInstallationAsync(update, cancellationToken);
        for (var attempt = 1; attempt <= 3; attempt++)
        {
            update.Store.WriteResult(new InstallationResult { ExitCode = 1603 });
            await update.RestartAsync();
            var state = await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Failed, cancellationToken);
            failures.Add(state.Failure!);

            if (state.Failure!.CanRetry)
            {
                update.CloseRevit();
                await update.Service.InstallAsync(cancellationToken);
                await WaitForInstallationStartAsync(update, cancellationToken);
            }
        }

        await update.Service.InstallAsync(cancellationToken);
        var lastState = await update.Service.GetStateAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(failures.Select(static failure => failure.CanRetry)).IsEquivalentTo([true, true, false], CollectionOrdering.Matching);
            await Assert.That(failures.Select(static failure => failure.Code)).IsEquivalentTo([1603, 1603, (int?)1603]);
            await Assert.That(lastState.Stage).IsEqualTo(UpdateStage.Failed);
            await Assert.That(lastState.Release!.DownloadUrl).IsEqualTo($"https://example.com/{TestUpdate.PackageName}");
        }
    }

    [Test]
    public async Task Start_UpdaterWithoutResult_CountsFailureOnce(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await StartInstallationAsync(update, cancellationToken);

        // Act
        await update.RestartAsync();
        await update.RestartAsync();
        var state = await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Failed, cancellationToken);

        // Assert
        await Assert.That(state.Failure).IsEqualTo(new UpdateFailure { Step = UpdateStep.Installation, Cause = UpdateFailureCause.Installer, CanRetry = true });
        await Assert.That(update.Store.ReadRecord().FailureCount).IsEqualTo(1);
    }

    [Test]
    public async Task Check_LaterReleaseAfterFailures_ResetsCount(CancellationToken cancellationToken)
    {
        // Arrange
        await using var update = new TestUpdate();
        await StartInstallationAsync(update, cancellationToken);
        await update.RestartAsync();
        update.Releases.Pages = [[FakeReleaseSource.CreateRelease("2027.1.1", "RevitLookup-2027.1.1-SingleUser.msi")]];

        // Act
        await update.RunAsync(service => service.CheckAsync(cancellationToken), UpdateStage.Available, cancellationToken);

        // Assert
        await Assert.That(update.Store.ReadRecord().FailureCount).IsEqualTo(0);
    }

    private static async Task StartInstallationAsync(TestUpdate update, CancellationToken cancellationToken)
    {
        await update.DownloadAsync(cancellationToken);
        update.CloseRevit();
        await update.Service.InstallAsync(cancellationToken);
        await WaitForInstallationStartAsync(update, cancellationToken);
    }

    private static async Task WaitForInstallationStartAsync(TestUpdate update, CancellationToken cancellationToken)
    {
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await using var registration = update.Service.InstallationStarted.Register(started.SetResult);
        await started.Task.WaitAsync(cancellationToken);
    }
}
