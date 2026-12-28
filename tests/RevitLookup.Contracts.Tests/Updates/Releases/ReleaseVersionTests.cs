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

using RevitLookup.Contracts.Updates.Releases;

namespace RevitLookup.Contracts.Tests.Updates.Releases;

internal sealed class ReleaseVersionTests
{
    [Test]
    [Arguments("2027.1.0", 2027, 1, 0, false)]
    [Arguments("2021.5.14", 2021, 5, 14, false)]
    [Arguments("2027.1.0-preview.2", 2027, 1, 0, true)]
    public async Task TryParse_Version_ReturnsParts(string text, int major, int minor, int patch, bool isPreview)
    {
        // Act
        var isParsed = ReleaseVersion.TryParse(text, out var version);

        // Assert
        await Assert.That(isParsed).IsTrue();
        await Assert.That(version).IsEqualTo(new ReleaseVersion(major, minor, patch, isPreview));
    }

    [Test]
    [Arguments("")]
    [Arguments("2027")]
    [Arguments("2027.1")]
    [Arguments("2027.1.0.5")]
    [Arguments("2027.1.x")]
    [Arguments("2027.-1.0")]
    public async Task TryParse_OtherText_ReturnsFalse(string text)
    {
        await Assert.That(ReleaseVersion.TryParse(text, out _)).IsFalse();
    }

    [Test]
    [Arguments("2027.0.4", "2027.0.10")]
    [Arguments("2027.0.10", "2027.1.0")]
    [Arguments("2027.1.0-preview.2", "2027.1.0")]
    [Arguments("2027.0.4", "2027.1.0-preview.1")]
    public async Task CompareTo_LaterVersion_IsGreater(string earlierText, string laterText)
    {
        // Arrange
        ReleaseVersion.TryParse(earlierText, out var earlier);
        ReleaseVersion.TryParse(laterText, out var later);

        // Assert
        await Assert.That(later.CompareTo(earlier)).IsPositive();
    }
}
