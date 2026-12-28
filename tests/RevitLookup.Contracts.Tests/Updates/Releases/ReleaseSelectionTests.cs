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

using RevitLookup.Contracts.Updates.Installation;
using RevitLookup.Contracts.Updates.Releases;

namespace RevitLookup.Contracts.Tests.Updates.Releases;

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
            await Assert.That(update.Release.DownloadUrl).IsNull();
            await Assert.That(update.Release.Version).IsEqualTo("2021.5.4");
            await Assert.That(update.Release.PageUrl).IsEqualTo(PreviousRelease.PageUrl);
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
        await Assert.That(update!.Release.Version).IsEqualTo("2027.1.0");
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
