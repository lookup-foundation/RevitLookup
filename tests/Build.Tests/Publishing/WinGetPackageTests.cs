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

using Build.Pipeline.Publishing;
using Build.Pipeline.Versioning;

namespace Build.Tests.Publishing;

internal sealed class WinGetPackageTests
{
    [Test]
    public async Task CreateUpdateOptions_AddinVersion_ReferencesInstallersOfVersionOfRevit()
    {
        // Arrange
        var addin = new AddinVersion
        {
            Configuration = "Release.R26",
            RevitVersion = 2026,
            Version = "2026.1.4"
        };

        // Act
        var options = PublishWinGetModule.CreateUpdateOptions(addin, ["RevitLookup-2026.1.4-SingleUser.msi"], "https://github.com/lookup-foundation/RevitLookup/releases/download/2027.0.4");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(options.PackageIdentifier).IsEqualTo("LookupFoundation.RevitLookup.2026");
            await Assert.That(options.Version).IsEqualTo("2026.1.4");
            await Assert.That(options.Urls!).IsEquivalentTo(["https://github.com/lookup-foundation/RevitLookup/releases/download/2027.0.4/RevitLookup-2026.1.4-SingleUser.msi"]);
        }
    }
}
