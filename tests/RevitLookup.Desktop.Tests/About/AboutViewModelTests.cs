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
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Updates;
using RevitLookup.Desktop.About;
using RevitLookup.Desktop.About.Releases;
using RevitLookup.Desktop.About.Updates;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Tests.About.Updates;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.About;

internal sealed class AboutViewModelTests : IDisposable
{
    private static readonly IReadOnlyList<Release> Changelog = ReleaseNotes.ReadChangelog();

    private readonly UpdateMonitor _monitor;
    private readonly RevitSession _session = new();
    private readonly FakeTimeProvider _timeProvider = new();
    private readonly UpdateViewModel _update;
    private readonly FakeUpdates _updates = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="AboutViewModelTests" /> class.
    /// </summary>
    public AboutViewModelTests()
    {
        // The posted calls run immediately
        SynchronizationContext.SetSynchronizationContext(new ImmediateSynchronizationContext());
        _monitor = new UpdateMonitor(_updates, NullLogger<UpdateMonitor>.Instance);
        _update = new UpdateViewModel(_monitor, _session, _timeProvider);
    }

    [Test]
    public async Task Releases_WithoutResponse_MarksRunningVersionInChangelog()
    {
        // Act
        using var latest = CreateAbout(Changelog[0].Name);
        using var earlier = CreateAbout(Changelog[1].Name);
        using var other = CreateAbout("2026.1.4");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(latest.Releases.Select(static release => release.Name)).IsEquivalentTo(Changelog.Select(static release => release.Name), CollectionOrdering.Matching);
            await Assert.That(FindStatuses(latest)).IsEquivalentTo([$"{Changelog[0].Name} Installed"]);
            await Assert.That(FindStatuses(earlier)).IsEquivalentTo([$"{Changelog[1].Name} Installed"]);
            await Assert.That(FindStatuses(other)).IsEmpty().Because("the changelog has only the version for the latest Revit");
        }
    }

    [Test]
    public async Task Releases_SameReleasesInResponse_PreservesEntries(CancellationToken cancellationToken)
    {
        // Arrange
        using var about = CreateAbout("2026.1.4");
        await _monitor.RunAsync(cancellationToken);
        var changeCount = 0;
        about.Releases.CollectionChanged += (_, _) => changeCount++;

        // Act
        Report(UpdateStage.Latest, [.. Changelog.Select(static (release, index) => CreateRelease(release.Name, $"2026.1.{4 - index}"))]);
        var statuses = FindStatuses(about);
        Report(UpdateStage.Failed, releases: null);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(changeCount).IsEqualTo(0).Because("the view draws a changed entry again");
            await Assert.That(statuses).IsEquivalentTo([$"{Changelog[0].Name} Installed"]);
            await Assert.That(FindStatuses(about)).IsEquivalentTo(statuses);
        }
    }

    [Test]
    public async Task Releases_SkippedReleases_AreAboveInstalledOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var about = CreateAbout("2026.1.4");
        await _monitor.RunAsync(cancellationToken);
        var changelogEntries = about.Releases.ToArray();
        IReadOnlyList<UpdateRelease> releases =
        [
            CreateRelease("2028.0.1", "2026.2.1"),
            CreateRelease("2028.0.0", "2026.2.0"),
            .. Changelog.Select(static (release, index) => CreateRelease(release.Name, $"2026.1.{4 - index}"))
        ];

        // Act
        Report(UpdateStage.Available, releases);
        var statuses = FindStatuses(about);
        Report(UpdateStage.Latest, releases);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(about.Releases.Take(2).Select(static release => (release.Name, release.Notes))).IsEquivalentTo([("2028.0.1", "The notes of 2028.0.1"), ("2028.0.0", "The notes of 2028.0.0")], CollectionOrdering.Matching);
            await Assert.That(about.Releases.Skip(2).SequenceEqual(changelogEntries)).IsTrue();
            await Assert.That(statuses).IsEquivalentTo(["2028.0.1 Available", $"{Changelog[0].Name} Installed"], CollectionOrdering.Matching);
            await Assert.That(FindStatuses(about)).IsEquivalentTo([$"{Changelog[0].Name} Installed"]).Because("the latest release replaced the files, and the open Revit runs the previous one");
        }
    }

    [Test]
    public async Task Releases_OtherReleasesInResponse_ReplacesChangelog(CancellationToken cancellationToken)
    {
        // Arrange
        using var about = CreateAbout("1.0.0");
        await _monitor.RunAsync(cancellationToken);

        // Act
        Report(UpdateStage.Latest, [CreateRelease("1.0.0", "1.0.0"), CreateRelease("0.9.0", version: null)]);

        // Assert
        await Assert.That(about.Releases.Select(static release => release.Name)).IsEquivalentTo(["1.0.0", "0.9.0"], CollectionOrdering.Matching);
        await Assert.That(FindStatuses(about)).IsEquivalentTo(["1.0.0 Installed"]);
    }

    [Test]
    public async Task ExpandLatestRelease_ResponseBeforeOpening_ExpandsOnlyLatestOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var about = CreateAbout("1.0.0");
        await _monitor.RunAsync(cancellationToken);
        Report(UpdateStage.Latest, [CreateRelease("1.0.0", "1.0.0")]);
        Report(UpdateStage.Available, [CreateRelease("1.1.0", "1.1.0"), CreateRelease("1.0.0", "1.0.0")]);

        // Act
        about.ExpandLatestRelease();

        // Assert
        await Assert.That(FindExpanded(about)).IsEquivalentTo(["1.1.0"]);
    }

    [Test]
    public async Task Releases_NewListAfterOpening_PreservesExpandedReleases(CancellationToken cancellationToken)
    {
        // Arrange
        using var about = CreateAbout("1.0.0");
        await _monitor.RunAsync(cancellationToken);
        Report(UpdateStage.Latest, [CreateRelease("1.0.0", "1.0.0"), CreateRelease("0.9.0", version: null), CreateRelease("0.8.0", version: null)]);
        about.ExpandLatestRelease();
        about.Releases[0].IsExpanded = false;
        about.Releases[1].IsExpanded = true;

        // Act
        Report(UpdateStage.Available, [CreateRelease("1.1.0", "1.1.0"), CreateRelease("1.0.0", "1.0.0"), CreateRelease("0.9.0", version: null) with { Notes = "Corrected notes" }, CreateRelease("0.8.0", version: null)]);

        // Assert
        await Assert.That(FindExpanded(about)).IsEquivalentTo(["0.9.0"]);
        await Assert.That(about.Releases[2].Notes).IsEqualTo("Corrected notes");
    }

    [Test]
    [Arguments(true, "1.0.0")]
    [Arguments(false, "")]
    public async Task Releases_ListWithoutCommonRelease_ExpandsLatestOne(bool isExpanded, string expectedNames, CancellationToken cancellationToken)
    {
        // Arrange
        using var about = CreateAbout("1.0.0");
        await _monitor.RunAsync(cancellationToken);
        about.ExpandLatestRelease();
        about.Releases[0].IsExpanded = isExpanded;

        // Act
        Report(UpdateStage.Latest, [CreateRelease("1.0.0", "1.0.0"), CreateRelease("0.9.0", version: null)]);

        // Assert
        await Assert.That(string.Join(' ', FindExpanded(about))).IsEqualTo(expectedNames);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _update.Dispose();
    }

    private AboutViewModel CreateAbout(string productVersion)
    {
        _session.Initialize(new InitializeResult { ProtocolVersion = "1.0", ProductVersion = productVersion, RevitVersion = "2026", Language = "en-US", Capabilities = [], Documents = [] }, processId: null);

        return new AboutViewModel(_session, _update);
    }

    private void Report(UpdateStage stage, IReadOnlyList<UpdateRelease>? releases)
    {
        _updates.Report(new UpdateState { Stage = stage, Releases = releases });
        _timeProvider.Advance(InspectorViewModel.ReplacementDelay);
    }

    private static UpdateRelease CreateRelease(string name, string? version)
    {
        return new UpdateRelease { Name = name, Version = version, Notes = $"The notes of {name}", PageUrl = $"https://example.com/{name}" };
    }

    private static IReadOnlyList<string> FindExpanded(AboutViewModel about)
    {
        return [.. about.Releases.Where(static release => release.IsExpanded).Select(static release => release.Name)];
    }

    private static IReadOnlyList<string> FindStatuses(AboutViewModel about)
    {
        return [.. about.Releases.Where(static release => release.Status is not null).Select(static release => $"{release.Name} {release.Status}")];
    }
}
