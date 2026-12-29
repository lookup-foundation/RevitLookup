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

using RevitLookup.Desktop.About.Releases;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.About.Releases;

internal sealed class ReleaseNotesTests
{
    [Test]
    public async Task ReadChangelog_Resource_ReturnsReleasesOfLastYear()
    {
        // Act
        var releases = ReleaseNotes.ReadChangelog();

        // Assert
        await Assert.That(releases).IsNotEmpty();
        await Assert.That(releases.Select(release => release.Name.Split('.')[0]).Distinct()).HasSingleItem();
        await Assert.That(releases).All(release => release.Notes.Trim().Length > 0);
    }

    [Test]
    public async Task ParseChangelog_EarlierYear_EndsAtItsFirstRelease()
    {
        // Arrange
        using var reader = new StringReader("""
                                            # Changelog

                                            # **2027.0.1**

                                            Second release

                                            # 2026-05-01 **2027.0.0**

                                            First release

                                            # 2025-07-26 **2026.0.1**

                                            Earlier year
                                            """);

        // Act
        var releases = ReleaseNotes.ParseChangelog(reader);

        // Assert
        await Assert.That(releases.Select(release => $"{release.Name}: {release.Notes.Trim()}")).IsEquivalentTo(["2027.0.1: Second release", "2027.0.0: First release"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task ParseChangelog_ReleaseWithoutYear_ReturnsReleasesOfLatestYear()
    {
        // Arrange
        using var reader = new StringReader("""
                                            # Changelog

                                            # **Unreleased**

                                            Next release

                                            # **2027.0.1**

                                            Last release

                                            # 2025-07-26 **2026.0.1**

                                            Earlier year
                                            """);

        // Act
        var releases = ReleaseNotes.ParseChangelog(reader);

        // Assert
        await Assert.That(releases.Select(release => release.Name)).IsEquivalentTo(["Unreleased", "2027.0.1"], CollectionOrdering.Matching);
    }
}
