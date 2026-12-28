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

namespace RevitLookup.Contracts.Tests.Updates.Installation;

internal sealed class InstalledProductTests
{
    [Test]
    [Arguments(Environment.SpecialFolder.ApplicationData, InstallationKind.SingleUser)]
    [Arguments(Environment.SpecialFolder.CommonApplicationData, InstallationKind.MultiUser)]
    public async Task FindKind_FolderOfInstaller_ReturnsKind(Environment.SpecialFolder root, InstallationKind kind)
    {
        // Arrange
        var folder = Path.Combine(Environment.GetFolderPath(root), "Autodesk", "Revit", "Addins", "2026", "RevitLookup", "Cli");

        // Assert
        await Assert.That(InstalledProduct.FindKind(folder, "2026")).IsEqualTo(kind);
    }

    [Test]
    public async Task FindKind_FolderOfBundle_ReturnsBundle()
    {
        // Arrange
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "Autodesk", "ApplicationPlugins", "RevitLookup.bundle", "Contents", "2026", "RevitLookup", "Cli");

        // Assert
        await Assert.That(InstalledProduct.FindKind(folder, "2026")).IsEqualTo(InstallationKind.Bundle);
    }

    [Test]
    [Arguments("2025")]
    [Arguments("20261")]
    public async Task FindKind_FolderOfOtherVersion_ReturnsNull(string version)
    {
        // Arrange
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Autodesk", "Revit", "Addins", version, "RevitLookup", "Cli");

        // Assert
        await Assert.That(InstalledProduct.FindKind(folder, "2026")).IsNull();
    }

    [Test]
    public async Task Find_BuildWithoutReleaseVersion_IsEarliestVersion()
    {
        // Arrange
        var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Autodesk", "Revit", "Addins", "2026", "RevitLookup", "Cli");

        // Act
        var product = InstalledProduct.Find("2026", folder);

        // Assert
        await Assert.That(product!.Version).IsEqualTo(new ReleaseVersion(2026, Minor: 0, Patch: 0, IsPreview: true));
    }

    [Test]
    public async Task Find_OutputOfBuild_ReturnsNull()
    {
        await Assert.That(InstalledProduct.Find("2026", AppContext.BaseDirectory)).IsNull();
    }
}
