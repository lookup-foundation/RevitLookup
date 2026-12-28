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

using Build.Pipeline.Publishing.Changelog;
using Build.Pipeline.Versioning;

namespace Build.Tests.Publishing;

internal sealed class ChangelogSectionTests
{
    private const string Changelog = """
                                     # Changelog

                                     # **2027.0.4**

                                     The release after 2027.0.3.

                                     ## Fixes

                                     - The first fix.

                                     # **2027.0.4-preview.1**

                                     The preview.

                                     # **2027.0.3**

                                     # **2027.0.10**

                                     The tenth release.
                                     """;

    [Test]
    [Arguments("2027.0.4", "The release after 2027.0.3.\n\n## Fixes\n\n- The first fix.")]
    [Arguments("2027.0.4-preview.1", "The preview.")]
    [Arguments("2027.0.10", "The tenth release.")]
    public async Task Find_VersionWithSection_ReturnsTextOfVersion(string version, string expectedSection)
    {
        await Assert.That(ChangelogSection.Find(Changelog, version)).IsEqualTo(expectedSection);
    }

    [Test]
    [Arguments("2027.0.3")]
    [Arguments("2027.0.1")]
    [Arguments("2027.0.5")]
    public async Task Find_VersionWithoutText_ReturnsNull(string version)
    {
        await Assert.That(ChangelogSection.Find(Changelog, version)).IsNull();
    }

    [Test]
    [Arguments("The notes.", "2027.0.3", "The notes.\n\n**Full changelog**: https://github.com/lookup-foundation/RevitLookup/compare/2027.0.3...2027.0.4")]
    [Arguments("The notes.", null, "The notes.")]
    [Arguments("**Full Changelog**: link", "2027.0.3", "**Full Changelog**: link")]
    public async Task AppendCompareUrl_ReleaseNotes_ContainOneLinkToPreviousRelease(string changelog, string? previousVersion, string expectedChangelog)
    {
        // Arrange
        var versioning = new ResolveVersioningResult
        {
            Version = "2027.0.4",
            PreviousVersion = previousVersion,
            Addins = []
        };

        // Act
        var result = GenerateGitHubChangelogModule.AppendCompareUrl(changelog, versioning, "lookup-foundation/RevitLookup");

        // Assert
        await Assert.That(result).IsEqualTo(expectedChangelog);
    }
}
