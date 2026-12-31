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
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Updates;
using RevitLookup.Desktop.About;
using RevitLookup.Desktop.About.Releases;
using RevitLookup.Desktop.About.Updates;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Tests.About.Updates;
using RevitLookup.ServiceDefaults.Folders;
using RevitLookup.Testing.Updates;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.About;

internal sealed class AboutViewModelTests : IDisposable
{
    private static readonly IReadOnlyList<UpdateRelease> InstalledReleases = [CreateRelease("2027.0.4", "2026.1.4"), CreateRelease("2027.0.3", "2026.1.3")];

    private readonly UpdateMonitor _monitor;
    private readonly RevitSession _session;
    private readonly FakeTimeProvider _timeProvider = new();
    private readonly UpdateViewModel _update;
    private readonly FakeUpdates _updates = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="AboutViewModelTests" /> class.
    /// </summary>
    public AboutViewModelTests()
    {
        var synchronizationContext = new ImmediateSynchronizationContext();
        _session = new RevitSession(synchronizationContext);
        _monitor = new UpdateMonitor(_updates, synchronizationContext, NullLogger<UpdateMonitor>.Instance);
        _update = new UpdateViewModel(_monitor, _session, synchronizationContext, _timeProvider);
    }

    [Test]
    public async Task Releases_BeforeFirstResponse_AreLoading()
    {
        // Act
        using var about = CreateAbout("2026.1.4");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(about.IsLoading).IsTrue();
            await Assert.That(about.HasNoReleases).IsFalse();
            await Assert.That(about.HasNextRelease).IsFalse();
        }
    }

    [Test]
    [Arguments(UpdateStage.Failed, "The connection to GitHub failed. Check your network and try again.")]
    [Arguments(UpdateStage.Latest, "GitHub has no release for Revit 2026.")]
    public async Task Releases_SearchWithoutResult_AreEmptyWithCause(UpdateStage stage, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        using var about = CreateAbout("2026.1.4");
        await StartMonitorAsync(cancellationToken);

        // Act
        Report(stage, releases: null);
        var state = (about.IsLoading, about.HasNoReleases, about.EmptyText);
        Report(UpdateStage.Checking, releases: null);
        var isLoadingAgain = about.IsLoading;
        Report(UpdateStage.Latest, InstalledReleases);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(state).IsEqualTo((false, true, expectedText));
            await Assert.That(isLoadingAgain).IsTrue();
            await Assert.That(about.IsLoading || about.HasNoReleases).IsFalse();
        }
    }

    [Test]
    public async Task Releases_StoredReleases_AreVisibleDuringCheckAndAfterIt(CancellationToken cancellationToken)
    {
        // Arrange
        using var about = CreateAbout("2026.1.4");
        await StartMonitorAsync(cancellationToken);
        Report(UpdateStage.Checking, InstalledReleases);
        ShowReleases(about);
        var statusesDuringCheck = FindStatuses(about);
        var changeCount = 0;
        about.Releases.CollectionChanged += (_, _) => changeCount++;

        // Act
        Report(UpdateStage.Latest, [.. InstalledReleases.Select(static release => release with { })]);
        Report(UpdateStage.Failed, InstalledReleases);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(about.Releases.Select(static release => release.Name)).IsEquivalentTo(["2027.0.4", "2027.0.3"], CollectionOrdering.Matching);
            await Assert.That(changeCount).IsEqualTo(0).Because("the view draws a changed entry again");
            await Assert.That(statusesDuringCheck).IsEquivalentTo(["2027.0.4 Installed"]);
            await Assert.That(FindStatuses(about)).IsEquivalentTo(statusesDuringCheck);
        }
    }

    [Test]
    public async Task Releases_ClearedCache_AreLoading(CancellationToken cancellationToken)
    {
        // Arrange
        using var about = CreateAbout("2026.1.4");
        await StartMonitorAsync(cancellationToken);
        Report(UpdateStage.Latest, InstalledReleases);

        // Act
        Report(UpdateStage.Checking, releases: null);

        // Assert
        await Assert.That(about.Releases).IsEmpty();
        await Assert.That(about.IsLoading).IsTrue();
    }

    [Test]
    public async Task Releases_SkippedReleases_AreAboveInstalledOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var about = CreateAbout("2026.1.4");
        await StartMonitorAsync(cancellationToken);
        Report(UpdateStage.Latest, InstalledReleases);
        ShowReleases(about);
        var entries = about.Releases.ToArray();
        IReadOnlyList<UpdateRelease> releases = [CreateRelease("2028.0.1", "2026.2.1"), CreateRelease("2028.0.0", "2026.2.0"), .. InstalledReleases];

        // Act
        Report(UpdateStage.Available, releases);
        var statuses = FindStatuses(about);
        Report(UpdateStage.Checking, releases);
        var statusesDuringCheck = FindStatuses(about);
        Report(UpdateStage.Latest, releases);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(about.Releases.Take(2).Select(static release => (release.Name, release.Notes))).IsEquivalentTo([("2028.0.1", "The notes of 2028.0.1"), ("2028.0.0", "The notes of 2028.0.0")], CollectionOrdering.Matching);
            await Assert.That(about.Releases.Skip(2).SequenceEqual(entries)).IsTrue();
            await Assert.That(statuses).IsEquivalentTo(["2028.0.1 Available", "2027.0.4 Installed"], CollectionOrdering.Matching);
            await Assert.That(statusesDuringCheck).IsEquivalentTo(statuses, CollectionOrdering.Matching);
            await Assert.That(FindStatuses(about)).IsEquivalentTo(["2027.0.4 Installed"]).Because("the latest release replaced the files, and the open Revit runs the previous one");
        }
    }

    [Test]
    public async Task Releases_UnpublishedRunningVersion_HaveNoStatus(CancellationToken cancellationToken)
    {
        // Arrange
        using var about = CreateAbout("2026.2.0-preview.1");
        await StartMonitorAsync(cancellationToken);

        // Act
        Report(UpdateStage.Checking, InstalledReleases);
        ShowReleases(about);

        // Assert
        await Assert.That(about.Releases).Count().IsEqualTo(2);
        await Assert.That(FindStatuses(about)).IsEmpty();
    }

    [Test]
    public async Task Releases_Publication_HasDateWithMonthName(CancellationToken cancellationToken)
    {
        // Arrange
        using var about = CreateAbout("2026.1.4");
        await StartMonitorAsync(cancellationToken);
        var publicationTime = new DateTime(2027, 3, 9, 12, 0, 0, DateTimeKind.Local);

        // Act
        Report(UpdateStage.Latest, [InstalledReleases[0] with { PublishedAt = publicationTime }]);

        // Assert
        await Assert.That(about.Releases.Single().Date).IsEqualTo("9 March 2027");
    }

    [Test]
    public async Task Releases_NewListAfterScroll_ContainsEachVisibleRelease(CancellationToken cancellationToken)
    {
        // Arrange
        using var about = CreateAbout("1.0.0");
        await StartMonitorAsync(cancellationToken);
        IReadOnlyList<UpdateRelease> releases = [CreateRelease("1.0.0", "1.0.0"), CreateRelease("0.9.0", version: null), CreateRelease("0.8.0", version: null)];
        Report(UpdateStage.Latest, releases);
        about.ShowNextRelease();
        var installedRelease = about.Releases[0];

        // Act
        Report(UpdateStage.Available, [CreateRelease("1.1.0", "1.1.0"), releases[0], releases[1] with { Notes = "Corrected notes" }, releases[2]]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(about.Releases.Select(static release => release.Name)).IsEquivalentTo(["1.1.0", "1.0.0", "0.9.0"], CollectionOrdering.Matching);
            await Assert.That(about.Releases[1]).IsSameReferenceAs(installedRelease);
            await Assert.That(about.Releases[2].Notes).IsEqualTo("Corrected notes");
        }
    }

    [Test]
    public async Task Releases_LongerListAfterLastRelease_ContainsNextOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var about = CreateAbout("1.0.0");
        await StartMonitorAsync(cancellationToken);
        IReadOnlyList<UpdateRelease> releases = [CreateRelease("1.0.0", "1.0.0"), CreateRelease("0.9.0", version: null), CreateRelease("0.8.0", version: null)];
        Report(UpdateStage.Latest, [releases[0]]);
        ShowReleases(about);

        // Act
        Report(UpdateStage.Latest, releases);

        // Assert
        await Assert.That(about.Releases.Select(static release => release.Name)).IsEquivalentTo(["1.0.0", "0.9.0"], CollectionOrdering.Matching).Because("the view requests a release only after a change of its layout");
        await Assert.That(about.HasNextRelease).IsTrue();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _update.Dispose();
        _monitor.Dispose();
    }

    private async Task StartMonitorAsync(CancellationToken cancellationToken)
    {
        await _monitor.StartAsync(cancellationToken);
        await _monitor.ExecuteTask!;
    }

    private AboutViewModel CreateAbout(string productVersion)
    {
        _session.Initialize(new InitializeResult { ProtocolVersion = "1.0", ProductVersion = productVersion, RevitVersion = "2026", Language = "en-US", Capabilities = [], Documents = [], BackgroundColor = "#FFFFFF" }, processId: null);

        return new AboutViewModel(_session, _update, Options.Create(new ProductFolderOptions { RoamingDataPath = "Roaming", LocalDataPath = "Local" }));
    }

    private void Report(UpdateStage stage, IReadOnlyList<UpdateRelease>? releases)
    {
        _updates.Report(new UpdateState { Stage = stage, Releases = releases, Failure = stage is UpdateStage.Failed ? new UpdateFailure { Step = UpdateStep.Check, Cause = UpdateFailureCause.Connection, CanRetry = true } : null });
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);
    }

    private static UpdateRelease CreateRelease(string name, string? version)
    {
        return new UpdateRelease { Name = name, Version = version, Notes = $"The notes of {name}", PublishedAt = DateTimeOffset.UnixEpoch, PageUrl = $"https://example.com/{name}" };
    }

    private static void ShowReleases(AboutViewModel about)
    {
        while (about.HasNextRelease)
        {
            about.ShowNextRelease();
        }
    }

    private static IReadOnlyList<string> FindStatuses(AboutViewModel about)
    {
        return [.. about.Releases.Where(static release => release.Status is not null).Select(static release => $"{release.Name} {release.Status}")];
    }
}
