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

using Build.Pipeline.Packaging;
using Build.Pipeline.Versioning;
using Installer.Msi.Abstractions.Installation;
using TUnit.Assertions.Enums;

namespace Build.Tests.Packaging;

internal sealed class InstallerManifestTests
{
    [Test]
    public async Task CreateManifest_AddinVersion_HasVersionAndCodeOfVersionOfRevit()
    {
        // Arrange
        var upgradeCode = Guid.NewGuid();
        var addin = new AddinVersion
        {
            Configuration = "Release.R26",
            RevitVersion = 2026,
            Version = "2026.1.4"
        };

        // Act
        var manifest = CreateInstallersModule.CreateManifest(addin, upgradeCode, "publish", "Installer.Msi.CustomActions.dll", "output");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(manifest.RevitVersion).IsEqualTo(2026);
            await Assert.That(manifest.UpgradeCode).IsEqualTo(upgradeCode);
            await Assert.That(manifest.OutputDirectory).IsEqualTo("output");
            await Assert.That(manifest.CustomActionsLibrary).IsEqualTo("Installer.Msi.CustomActions.dll");
            await Assert.That(manifest.GetPackageFileName(InstallationMode.SingleUser)).IsEqualTo("RevitLookup-2026.1.4-SingleUser.msi");
            await Assert.That(manifest.Files.Select(fileSet => fileSet.Role)).IsEquivalentTo(["payload", "addin"], CollectionOrdering.Matching).Because("Revit loads the add-in manifest, which is installed after the assemblies");
            await Assert.That(manifest.Files.Select(fileSet => fileSet.BasePath).Distinct()).IsEquivalentTo(["publish"]);
        }
    }
}
