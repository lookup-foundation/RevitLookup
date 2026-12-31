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

using RevitLookup.Updates.Installation;
using RevitLookup.Updates.Releases;
using TUnit.Assertions.Enums;

namespace RevitLookup.Updates.Tests.Releases;

internal sealed class ReleaseSelectionTests
{
    private static readonly PublishedRelease LatestRelease = FakeReleaseSource.CreateRelease("2027.1.0", "RevitLookup-2027.1.0-SingleUser.msi", "RevitLookup-2027.1.0-MultiUser.msi", "RevitLookup.bundle.zip");
    private static readonly PublishedRelease PreviousRelease = FakeReleaseSource.CreateRelease("2027.0.4", "RevitLookup-2021.5.4-SingleUser.msi", "RevitLookup-2021.5.4-MultiUser.msi", "RevitLookup-2027.0.4-SingleUser.msi", "RevitLookup.bundle.zip");

    private readonly FakeReleaseSource _source = new();

    [Test]
    [Arguments(2027, InstallationKind.SingleUser, "RevitLookup-2027.1.0-SingleUser.msi")]
    [Arguments(2027, InstallationKind.MultiUser, "RevitLookup-2027.1.0-MultiUser.msi")]
    [Arguments(2021, InstallationKind.SingleUser, "RevitLookup-2021.5.4-SingleUser.msi")]
    [Arguments(2021, InstallationKind.MultiUser, "RevitLookup-2021.5.4-MultiUser.msi")]
    public async Task FindLatest_LaterReleaseWithoutVersion_SearchesEarlierPages(int revitVersion, InstallationKind kind, string fileName, CancellationToken cancellationToken)
    {
        // Arrange
        _source.Pages = [[LatestRelease], [PreviousRelease]];

        // Act
        var update = await ReleaseSelection.FindLatestAsync(_source, CreateProduct(revitVersion, kind), cancellationToken);

        // Assert
        await Assert.That(update!.File!.Name).IsEqualTo(fileName);
    }

    [Test]
    public async Task FindLatest_VersionOnFirstPage_RequestsOnePage(CancellationToken cancellationToken)
    {
        // Arrange
        _source.Pages = [[LatestRelease], [PreviousRelease]];

        // Act
        await ReleaseSelection.FindLatestAsync(_source, CreateProduct(2027, InstallationKind.SingleUser), cancellationToken);

        // Assert
        await Assert.That(_source.PageRequestCount).IsEqualTo(1);
    }

    [Test]
    public async Task FindLatest_Bundle_ReturnsPageWithoutInstaller(CancellationToken cancellationToken)
    {
        // Arrange
        _source.Pages = [[LatestRelease, PreviousRelease]];

        // Act
        var update = await ReleaseSelection.FindLatestAsync(_source, CreateProduct(2021, InstallationKind.Bundle), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(update!.File).IsNull();
            await Assert.That(update.Releases[0].DownloadUrl).IsNull();
            await Assert.That(update.Releases[0].Version).IsEqualTo("2021.5.4");
            await Assert.That(update.Releases[0].PageUrl).IsEqualTo(PreviousRelease.PageUrl);
        }
    }

    [Test]
    public async Task FindLatest_PreviewsAndFilesWithoutChecksum_AreSkipped(CancellationToken cancellationToken)
    {
        // Arrange
        var preview = FakeReleaseSource.CreateRelease("2027.3.0-preview.1", "RevitLookup-2027.3.0-SingleUser.msi") with { IsPreview = true };
        var fileOfPreview = FakeReleaseSource.CreateRelease("2027.3.0", "RevitLookup-2027.3.0-preview.1-SingleUser.msi");
        var unverifiedRelease = FakeReleaseSource.CreateRelease("2027.2.0", "RevitLookup-2027.2.0-SingleUser.msi");
        unverifiedRelease = unverifiedRelease with { Files = [unverifiedRelease.Files[0] with { Sha256 = null }] };
        _source.Pages = [[preview, fileOfPreview, unverifiedRelease, LatestRelease]];

        // Act
        var update = await ReleaseSelection.FindLatestAsync(_source, CreateProduct(2027, InstallationKind.SingleUser), cancellationToken);

        // Assert
        await Assert.That(update!.Releases.Single().Version).IsEqualTo("2027.1.0");
    }

    [Test]
    public async Task FindLatest_SkippedReleases_ReturnsReleasesFromLatestOne(CancellationToken cancellationToken)
    {
        // Arrange
        var releaseForLaterRevit = FakeReleaseSource.CreateRelease("2027.2.0", "RevitLookup-2027.2.0-SingleUser.msi");
        var releaseWithoutInstaller = FakeReleaseSource.CreateRelease("2027.0.5", "RevitLookup-2027.0.5-SingleUser.msi");
        var latestRelease = FakeReleaseSource.CreateRelease("2027.1.0", "RevitLookup-2021.6.0-SingleUser.msi", "RevitLookup-2027.1.0-SingleUser.msi");
        _source.Pages = [[releaseForLaterRevit, latestRelease, releaseWithoutInstaller, PreviousRelease]];

        // Act
        var update = await ReleaseSelection.FindLatestAsync(_source, CreateProduct(2021, InstallationKind.SingleUser), cancellationToken);

        // Assert
        (string, string?)[] expectedReleases = [("2027.1.0", "2021.6.0"), ("2027.0.5", null), ("2027.0.4", "2021.5.4")];
        using (Assert.Multiple())
        {
            await Assert.That(update!.Releases.Select(static release => (release.Name, release.Version))).IsEquivalentTo(expectedReleases, CollectionOrdering.Matching);
            await Assert.That(update.Releases.Select(static release => release.Notes)).IsEquivalentTo(["The notes of 2027.1.0", "The notes of 2027.0.5", "The notes of 2027.0.4"], CollectionOrdering.Matching);
            await Assert.That(update.Releases.Count(static release => release.DownloadUrl is not null)).IsEqualTo(1).Because("RevitLookup installs only the latest release");
        }
    }

    [Test]
    [Arguments("2026.1.4", "2027.0.4 2027.0.3")]
    [Arguments("2026.0.1", "2027.0.4 2027.0.3 2026.0.1 2026.0.0")]
    [Arguments("2026.0.9", "2027.0.4 2027.0.3")]
    public async Task FindLatest_InstalledRelease_LimitsYears(string installedVersion, string expectedNames, CancellationToken cancellationToken)
    {
        // Arrange
        ReleaseVersion.TryParse(installedVersion, out var version);
        _source.Pages =
        [
            [
                FakeReleaseSource.CreateRelease("2027.0.4", "RevitLookup-2026.1.4-SingleUser.msi"),
                FakeReleaseSource.CreateRelease("2027.0.3", "RevitLookup-2026.1.3-SingleUser.msi"),
                FakeReleaseSource.CreateRelease("2026.0.1", "RevitLookup-2026.0.1-SingleUser.msi"),
                FakeReleaseSource.CreateRelease("2026.0.0", "RevitLookup-2026.0.0-SingleUser.msi"),
                FakeReleaseSource.CreateRelease("2022.0.4.1", "RevitLookup-2022.0.4.1-SingleUser.msi")
            ]
        ];

        // Act
        var update = await ReleaseSelection.FindLatestAsync(_source, new InstalledProduct(version, InstallationKind.SingleUser), cancellationToken);

        // Assert
        await Assert.That(string.Join(' ', update!.Releases.Select(static release => release.Name))).IsEqualTo(expectedNames);
    }

    [Test]
    public async Task FindLatest_LaterReleaseOfPreviousYear_ReturnsItBeforeInstalledOne(CancellationToken cancellationToken)
    {
        // Arrange
        _source.Pages = [[FakeReleaseSource.CreateRelease("2026.2.0", "RevitLookup-2026.2.0-SingleUser.msi"), FakeReleaseSource.CreateRelease("2027.0.4", "RevitLookup-2026.1.4-SingleUser.msi")]];

        // Act
        var update = await ReleaseSelection.FindLatestAsync(_source, new InstalledProduct(new ReleaseVersion(2026, 1, 4, IsPreview: false), InstallationKind.SingleUser), cancellationToken);

        // Assert
        await Assert.That(update!.Releases.Select(static release => release.Name)).IsEquivalentTo(["2026.2.0", "2027.0.4"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task FindLatest_NamesWithoutYear_ReturnsEachRelease(CancellationToken cancellationToken)
    {
        // Arrange
        _source.Pages = [[FakeReleaseSource.CreateRelease("1.1.0", "RevitLookup-1.1.0-SingleUser.msi"), FakeReleaseSource.CreateRelease("0.9.0", "RevitLookup-0.9.0-SingleUser.msi")]];

        // Act
        var update = await ReleaseSelection.FindLatestAsync(_source, new InstalledProduct(new ReleaseVersion(1, 0, 0, IsPreview: false), InstallationKind.SingleUser), cancellationToken);

        // Assert
        (string, string?)[] expectedReleases = [("1.1.0", "1.1.0"), ("0.9.0", null)];
        await Assert.That(update!.Releases.Select(static release => (release.Name, release.Version))).IsEquivalentTo(expectedReleases, CollectionOrdering.Matching);
    }

    [Test]
    public async Task FindLatest_OtherVersionsOfRevit_ReturnsNull(CancellationToken cancellationToken)
    {
        // Arrange
        _source.Pages = [[LatestRelease], [PreviousRelease]];

        // Act
        var update = await ReleaseSelection.FindLatestAsync(_source, CreateProduct(2024, InstallationKind.SingleUser), cancellationToken);

        // Assert
        await Assert.That(update).IsNull();
        await Assert.That(_source.PageRequestCount).IsEqualTo(2);
    }

    private static InstalledProduct CreateProduct(int revitVersion, InstallationKind kind)
    {
        return new InstalledProduct(new ReleaseVersion(revitVersion, Minor: 0, Patch: 0, IsPreview: false), kind);
    }
}
