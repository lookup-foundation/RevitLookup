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

using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Updates;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sections.About.Updates;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Testing.Updates;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.Sections.About.Updates;

internal sealed class UpdateViewModelTests : IDisposable
{
    private static readonly UpdateRelease Release = new()
    {
        Name = "2027.1.0",
        Version = "2027.1.0",
        Notes = "- Faster search",
        PublishedAt = DateTimeOffset.UnixEpoch,
        PageUrl = "https://example.com/page",
        DownloadUrl = "https://example.com/package.msi",
        SizeBytes = 5 * 1024 * 1024
    };

    private readonly UpdateMonitor _monitor;
    private readonly FakeTimeProvider _timeProvider = new(new DateTimeOffset(2027, 3, 12, 9, 30, 0, TimeSpan.Zero));
    private readonly FakeUpdates _updates = new();
    private readonly UpdateViewModel _viewModel;

    /// <summary>
    ///     Initializes a new instance of the <see cref="UpdateViewModelTests" /> class.
    /// </summary>
    public UpdateViewModelTests()
    {
        var synchronizationContext = new ImmediateSynchronizationContext();
        var session = new RevitSession(synchronizationContext);
        session.Initialize(new InitializeResult { ProtocolVersion = "1.0", ProductVersion = "2027.0.4", RevitVersion = "2027", Language = "en-US", Capabilities = [], Documents = [], BackgroundColor = "#FFFFFF" }, processId: null);

        _monitor = new UpdateMonitor(_updates, synchronizationContext, NullLogger<UpdateMonitor>.Instance);
        _viewModel = new UpdateViewModel(_monitor, session, synchronizationContext, _timeProvider);
    }

    [Test]
    [MethodDataSource(nameof(GetStates))]
    public async Task State_Stage_HasTextsAndNextStep(UpdateState state, string title, string? description, string? actionText, CancellationToken cancellationToken)
    {
        // Arrange
        await StartMonitorAsync(cancellationToken);

        // Act
        _updates.Report(state);
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_viewModel.Title).IsEqualTo(title);
            await Assert.That(_viewModel.Description).IsEqualTo(description);
            await Assert.That(_viewModel.ActionText).IsEqualTo(actionText);
        }
    }

    [Test]
    [MethodDataSource(nameof(GetFailures))]
    public async Task Description_Failure_NamesCauseAndNextStep(UpdateFailureCause cause, int? code, string description, CancellationToken cancellationToken)
    {
        // Arrange
        await StartMonitorAsync(cancellationToken);

        // Act
        _updates.Report(new UpdateState { Stage = UpdateStage.Failed, Failure = new UpdateFailure { Step = UpdateStep.Check, Cause = cause, Code = code, CanRetry = true } });
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);

        // Assert
        await Assert.That(_viewModel.Description).IsEqualTo(description);
        await Assert.That(_viewModel.ActionText).IsEqualTo("Try Again");
    }

    [Test]
    [Arguments("2027-03-12T08:12:00Z", "today, 08:12")]
    [Arguments("2027-03-11T23:59:00Z", "yesterday, 23:59")]
    [Arguments("2027-02-01T10:00:00Z", "1 February 2027, 10:00")]
    public async Task LastCheck_Time_IsRelativeToToday(string checkedAt, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        await StartMonitorAsync(cancellationToken);

        // Act
        _updates.Report(new UpdateState { Stage = UpdateStage.Latest, CheckedAt = DateTimeOffset.Parse(checkedAt, CultureInfo.InvariantCulture) });
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);

        // Assert
        await Assert.That(_viewModel.LastCheck).IsEqualTo(expectedText);
    }

    [Test]
    public async Task Link_StateWithoutCommand_ReturnsPageOrInstaller(CancellationToken cancellationToken)
    {
        // Arrange
        await StartMonitorAsync(cancellationToken);

        // Act
        _updates.Report(new UpdateState { Stage = UpdateStage.Available, Releases = [Release with { DownloadUrl = null }] });
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);
        var bundleLink = (_viewModel.ActionText, _viewModel.LinkText, _viewModel.Link);
        _updates.Report(CreateFailedInstallation(canRetry: false));
        var failureLink = (_viewModel.ActionText, _viewModel.LinkText, _viewModel.Link);
        _updates.Report(new UpdateState { Stage = UpdateStage.Available, Releases = [Release] });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(bundleLink).IsEqualTo((null, "Open Release Page", new Uri(Release.PageUrl)));
            await Assert.That(failureLink).IsEqualTo((null, "Download in Browser", new Uri(Release.DownloadUrl!)));
            await Assert.That(_viewModel.Link).IsNull();
        }
    }

    [Test]
    [MethodDataSource(nameof(GetCommands))]
    public async Task RunCommand_State_SendsNextStep(UpdateState state, string expectedCommand, CancellationToken cancellationToken)
    {
        // Arrange
        await StartMonitorAsync(cancellationToken);
        _updates.Report(state);
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);

        // Act
        await _viewModel.RunCommand.ExecuteAsync(null);

        // Assert
        await Assert.That(_updates.Commands).IsEquivalentTo([expectedCommand]);
    }

    [Test]
    public async Task RunCommand_DisconnectedBackgroundProcess_ShowsFailureWithNextStep(CancellationToken cancellationToken)
    {
        // Arrange
        _updates.Report(new UpdateState { Stage = UpdateStage.Latest });
        await StartMonitorAsync(cancellationToken);
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);
        _updates.IsDisconnected = true;

        // Act
        await _viewModel.RunCommand.ExecuteAsync(null);

        // Assert
        await Assert.That(_viewModel.Title).IsEqualTo("Failed to check for updates");
        await Assert.That(_viewModel.Description).IsEqualTo("Restart Revit and try again.");
        await Assert.That(_viewModel.ActionText).IsEqualTo("Try Again");
    }

    [Test]
    public async Task State_ShortCheck_PreservesPreviousState(CancellationToken cancellationToken)
    {
        // Arrange
        await StartMonitorAsync(cancellationToken);
        _updates.Report(new UpdateState { Stage = UpdateStage.Latest });
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);
        var stages = RecordStages();

        // Act
        _updates.Report(new UpdateState { Stage = UpdateStage.Checking });
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay - TimeSpan.FromMilliseconds(1));
        _updates.Report(new UpdateState { Stage = UpdateStage.Available, Releases = [Release] });
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);

        // Assert
        await Assert.That(stages).IsEquivalentTo([UpdateStage.Available], CollectionOrdering.Matching);
    }

    [Test]
    public async Task State_LongCheck_IsVisibleForReadableTime(CancellationToken cancellationToken)
    {
        // Arrange
        await StartMonitorAsync(cancellationToken);
        _updates.Report(new UpdateState { Stage = UpdateStage.Latest });
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);
        var stages = RecordStages();

        // Act
        _updates.Report(new UpdateState { Stage = UpdateStage.Checking });
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);
        var stageAfterDelay = _viewModel.State.Stage;
        _updates.Report(new UpdateState { Stage = UpdateStage.Latest });
        var stageAfterResult = _viewModel.State.Stage;
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);

        // Assert
        await Assert.That(stageAfterDelay).IsEqualTo(UpdateStage.Checking);
        await Assert.That(stageAfterResult).IsEqualTo(UpdateStage.Checking);
        await Assert.That(stages).IsEquivalentTo([UpdateStage.Checking, UpdateStage.Latest], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Description_LongCheck_IsTextOfPreviousState(CancellationToken cancellationToken)
    {
        // Arrange
        await StartMonitorAsync(cancellationToken);
        _updates.Report(new UpdateState { Stage = UpdateStage.Failed, Failure = new UpdateFailure { Step = UpdateStep.Check, Cause = UpdateFailureCause.Connection, CanRetry = true } });
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);
        var descriptionBeforeCheck = _viewModel.Description;

        // Act
        _updates.Report(new UpdateState { Stage = UpdateStage.Checking });
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_viewModel.Title).IsEqualTo("Checking for updates");
            await Assert.That(descriptionBeforeCheck).IsNotNull();
            await Assert.That(_viewModel.Description).IsEqualTo(descriptionBeforeCheck).Because("the card has the same height during a check");
        }
    }

    [Test]
    public async Task Progress_Download_FollowsEachReport(CancellationToken cancellationToken)
    {
        // Arrange
        await StartMonitorAsync(cancellationToken);
        _updates.Report(new UpdateState { Stage = UpdateStage.Downloading, Releases = [Release], DownloadedBytes = 0 });
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);

        // Act
        _updates.Report(new UpdateState { Stage = UpdateStage.Downloading, Releases = [Release], DownloadedBytes = Release.SizeBytes / 2 });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_viewModel.Progress).IsEqualTo(0.5);
            await Assert.That(_viewModel.IsInProgress).IsTrue();
            await Assert.That(_viewModel.IsIndeterminate).IsFalse();
            await Assert.That(_viewModel.Description).IsEqualTo("2.5 MB of 5.0 MB");
        }
    }

    [Test]
    public async Task OfferedRelease_RepeatedCheck_RemainsUntilItsEnd(CancellationToken cancellationToken)
    {
        // Arrange
        await StartMonitorAsync(cancellationToken);
        _updates.Report(new UpdateState { Stage = UpdateStage.Available, Releases = [Release] });

        // Act
        _updates.Report(new UpdateState { Stage = UpdateStage.Checking });
        var releaseDuringCheck = _monitor.OfferedRelease;
        _updates.Report(new UpdateState { Stage = UpdateStage.Latest, Releases = [Release] });

        // Assert
        await Assert.That(releaseDuringCheck).IsEqualTo(Release);
        await Assert.That(_monitor.OfferedRelease).IsNull();
    }

    public static IEnumerable<Func<(UpdateState State, string Title, string? Description, string? ActionText)>> GetStates()
    {
        var checkedAt = new DateTimeOffset(2027, 3, 12, 9, 12, 0, TimeSpan.Zero);

        yield return () => (new UpdateState { Stage = UpdateStage.Checking, CheckedAt = new DateTimeOffset(2027, 3, 12, 9, 5, 0, TimeSpan.Zero) }, "Checking for updates", null, "Check for Updates");
        yield return () => (new UpdateState { Stage = UpdateStage.Latest, CheckedAt = checkedAt }, "This is the latest version", "Last check: today, 09:12", "Check for Updates");
        yield return () => (new UpdateState { Stage = UpdateStage.Latest, Releases = [Release], CheckedAt = checkedAt }, "Version 2027.1.0 is installed", "Restart Revit to use it", "Check for Updates");
        yield return () => (new UpdateState { Stage = UpdateStage.Latest, Releases = [Release with { Version = "2027.0.4" }], CheckedAt = checkedAt }, "This is the latest version", "Last check: today, 09:12", "Check for Updates");
        yield return () => (new UpdateState { Stage = UpdateStage.Failed, CheckedAt = checkedAt, Failure = new UpdateFailure { Step = UpdateStep.Check, Cause = UpdateFailureCause.Connection, CanRetry = true } }, "Failed to check for updates", $"The connection to GitHub failed. Check your network and try again.{Environment.NewLine}Last check: today, 09:12", "Try Again");
        yield return () => (new UpdateState { Stage = UpdateStage.Ready, Releases = [Release], CheckedAt = checkedAt }, "Version 2027.1.0 is ready to install", $"The installation starts after the last Revit 2027 closes{Environment.NewLine}Last check: today, 09:12", "Install");
        yield return () => (new UpdateState { Stage = UpdateStage.Available, Releases = [Release], CheckedAt = checkedAt }, "Version 2027.1.0 is available", "Last check: today, 09:12", "Download");
        yield return () => (new UpdateState { Stage = UpdateStage.Downloading, Releases = [Release], DownloadedBytes = 0 }, "Downloading version 2027.1.0", "0.0 MB of 5.0 MB", "Cancel");
        yield return () => (new UpdateState { Stage = UpdateStage.Ready, Releases = [Release] }, "Version 2027.1.0 is ready to install", "The installation starts after the last Revit 2027 closes", "Install");
        yield return () => (new UpdateState { Stage = UpdateStage.Waiting, Releases = [Release] }, "Version 2027.1.0 installs when Revit closes", "Close each open Revit 2027 to start the installation", "Cancel");
        yield return () => (new UpdateState { Stage = UpdateStage.Installing, Releases = [Release] }, "Installing version 2027.1.0", "Restart Revit after the installation", null);
        yield return () => (new UpdateState { Stage = UpdateStage.Installing }, "Installing the update", "Restart Revit after the installation", null);
        yield return () => (CreateFailedInstallation(canRetry: true), "Failed to install version 2027.1.0", "Windows Installer returned error 1603. Try again.", "Try Again");
        yield return () => (CreateFailedInstallation(canRetry: false), "Failed to install version 2027.1.0", "The installation failed three times. Download the file and install it yourself.", null);
    }

    public static IEnumerable<Func<(UpdateFailureCause Cause, int? Code, string Description)>> GetFailures()
    {
        yield return static () => (UpdateFailureCause.Connection, null, "The connection to GitHub failed. Check your network and try again.");
        yield return static () => (UpdateFailureCause.Server, 503, "GitHub returned error 503. Try again later.");
        yield return static () => (UpdateFailureCause.Server, null, "GitHub returned an unexpected response. Try again later.");
        yield return static () => (UpdateFailureCause.RequestLimit, null, "GitHub received too many requests from your network. Try again in an hour.");
        yield return static () => (UpdateFailureCause.Storage, null, "Saving the file failed. Free up disk space and try again.");
        yield return static () => (UpdateFailureCause.DamagedFile, null, "The file is damaged. Download it again.");
        yield return static () => (UpdateFailureCause.Signature, null, "Another publisher signed the file. Download it again.");
        yield return static () => (UpdateFailureCause.AdministratorRights, null, "The installation requires administrator rights. Try again and confirm them.");
        yield return static () => (UpdateFailureCause.Installer, null, "The installer stopped early. Try again.");
        yield return static () => (UpdateFailureCause.UnknownFutureValue, null, "Restart Revit and try again.");
    }

    public static IEnumerable<Func<(UpdateState State, string Command)>> GetCommands()
    {
        yield return static () => (new UpdateState { Stage = UpdateStage.Latest }, "Check");
        yield return static () => (new UpdateState { Stage = UpdateStage.Available, Releases = [Release] }, "Download");
        yield return static () => (new UpdateState { Stage = UpdateStage.Downloading, Releases = [Release] }, "Cancel");
        yield return static () => (new UpdateState { Stage = UpdateStage.Ready, Releases = [Release] }, "Install");
        yield return static () => (new UpdateState { Stage = UpdateStage.Waiting, Releases = [Release] }, "Cancel");
        yield return static () => (CreateFailure(UpdateStep.Check), "Check");
        yield return static () => (CreateFailure(UpdateStep.Download), "Download");
        yield return static () => (CreateFailedInstallation(canRetry: true), "Install");
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _viewModel.Dispose();
        _monitor.Dispose();
    }

    private async Task StartMonitorAsync(CancellationToken cancellationToken)
    {
        await _monitor.StartAsync(cancellationToken);
        await _monitor.ExecuteTask!;
    }

    private static UpdateState CreateFailure(UpdateStep step)
    {
        return new UpdateState { Stage = UpdateStage.Failed, Releases = [Release], Failure = new UpdateFailure { Step = step, Cause = UpdateFailureCause.Connection, CanRetry = true } };
    }

    private static UpdateState CreateFailedInstallation(bool canRetry)
    {
        return new UpdateState { Stage = UpdateStage.Failed, Releases = [Release], Failure = new UpdateFailure { Step = UpdateStep.Installation, Cause = UpdateFailureCause.Installer, Code = 1603, CanRetry = canRetry } };
    }

    private List<UpdateStage> RecordStages()
    {
        var stages = new List<UpdateStage>();
        _viewModel.PropertyChanged += (_, eventArgs) =>
        {
            if (eventArgs.PropertyName is nameof(UpdateViewModel.State))
            {
                stages.Add(_viewModel.State.Stage);
            }
        };

        return stages;
    }
}
