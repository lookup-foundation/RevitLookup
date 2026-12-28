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

using System.Text.Json;
using Installer.Msi.Abstractions.Installation;
using Installer.Msi.Abstractions.Manifest;
using Installer.Msi.Abstractions.Serialization;

namespace Installer.Msi.Abstractions.Tests.Manifest;

internal sealed class InstallerManifestTests
{
    [Test]
    [Arguments(InstallationMode.SingleUser, "RevitLookup-2027.0.4-SingleUser.msi")]
    [Arguments(InstallationMode.MultiUser, "RevitLookup-2027.0.4-MultiUser.msi")]
    public async Task GetPackageFileName_InstallationMode_ReturnsNameThatReleasedVersionFinds(InstallationMode mode, string fileName)
    {
        await Assert.That(CreateManifest().GetPackageFileName(mode)).IsEqualTo(fileName);
    }

    [Test]
    public async Task DisplayName_VersionOfRevit_NamesProductAndRevit()
    {
        await Assert.That(CreateManifest().DisplayName).IsEqualTo("RevitLookup for Revit 2027");
    }

    [Test]
    public async Task Serialize_Manifest_ReadsBackWithSameValues()
    {
        // Arrange
        var manifest = CreateManifest();

        // Act
        var json = JsonSerializer.Serialize(manifest, InstallerJsonContext.Default.InstallerManifest);
        var result = JsonSerializer.Deserialize(json, InstallerJsonContext.Default.InstallerManifest);

        // Assert
        await Assert.That(result).IsEquivalentTo(manifest);
    }

    [Test]
    public async Task Deserialize_ManifestWithoutUpgradeCode_ThrowsJsonException()
    {
        // Arrange
        const string json = """{ "revitVersion": 2027, "version": "2027.0.4", "outputDirectory": "output", "customActionsLibrary": "Installer.Msi.CustomActions.dll", "files": [] }""";

        // Act and Assert
        await Assert.That(() => JsonSerializer.Deserialize(json, InstallerJsonContext.Default.InstallerManifest)).Throws<JsonException>();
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
            Files =
            [
                new InstallerManifest.FileSet
                {
                    Role = FileSetRoles.Payload,
                    BasePath = "publish",
                    Include = ["**"],
                    Exclude = ["**/*.addin"]
                }
            ]
        };
    }
}
