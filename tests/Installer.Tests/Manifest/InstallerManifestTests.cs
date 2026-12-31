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

using Installer.Msi.Abstractions.Installation;
using Installer.Msi.Abstractions.Manifest;

namespace Installer.Tests.Manifest;

internal sealed class InstallerManifestTests
{
    [Test]
    [Arguments(InstallationMode.SingleUser, "RevitLookup-2027.0.4-SingleUser.msi")]
    [Arguments(InstallationMode.MultiUser, "RevitLookup-2027.0.4-MultiUser.msi")]
    public async Task GetPackageFileName_InstallationMode_ReturnsNameThatReleasedVersionFinds(InstallationMode mode, string fileName)
    {
        await Assert.That(CreateManifest().GetPackageFileName(mode)).IsEqualTo(fileName);
    }

    private static InstallerManifest CreateManifest()
    {
        return new InstallerManifest
        {
            RevitVersion = 2027,
            Version = "2027.0.4",
            UpgradeCode = new Guid("8CCB4872-7F50-43C9-B3FE-50FEF55F96F4"),
            OutputDirectory = "output",
            CustomActionsLibrary = "Installer.Msi.CustomActions.dll",
            Files = []
        };
    }
}
