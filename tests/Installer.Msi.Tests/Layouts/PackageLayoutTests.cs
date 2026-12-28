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
using Installer.Msi.Layouts;
using WixSharp;

namespace Installer.Msi.Tests.Layouts;

internal sealed class PackageLayoutTests
{
    private const string UpgradeCode = "8CCB4872-7F50-43C9-B3FE-50FEF55F96F4";

    private readonly DirectoryInfo _contentRoot = Directory.CreateTempSubdirectory("Installer.Msi.Tests");

    [Before(Test)]
    public void WritePublishedAddin()
    {
        string[] files =
        [
            "RevitLookup.addin",
            "RevitLookup/RevitLookup.dll",
            "RevitLookup/RevitLookup.pdb",
            "RevitLookup/Desktop/RevitLookup.Desktop.exe",
            "RevitLookup/Symbols/RevitLookup.pdb"
        ];

        foreach (var file in files)
        {
            var path = Path.Combine(_contentRoot.FullName, "publish", file);
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            System.IO.File.WriteAllText(path, string.Empty);
        }
    }

    [After(Test)]
    public void DeletePublishedAddin()
    {
        _contentRoot.Delete(recursive: true);
    }

    [Test]
    [Arguments(InstallationMode.SingleUser, InstallScope.perUser, "RevitLookup-2027.0.4-SingleUser")]
    [Arguments(InstallationMode.MultiUser, InstallScope.perMachine, "RevitLookup-2027.0.4-MultiUser")]
    public async Task CreatePackageLayout_InstallationMode_HasIdentityOfReleasedInstaller(InstallationMode mode, InstallScope scope, string fileName)
    {
        // Act
        var project = CreateManifest(2027, "2027.0.4").CreatePackageLayout(_contentRoot, mode);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(project.OutFileName).IsEqualTo(fileName);
            await Assert.That(project.Name).IsEqualTo("RevitLookup");
            await Assert.That(project.UpgradeCode).IsEqualTo(new Guid(UpgradeCode));
            await Assert.That(project.Version).IsEqualTo(new Version(27, 0, 4));
            await Assert.That(project.Scope).IsEqualTo(scope);
            await Assert.That(project.ControlPanelInfo.Manufacturer).IsEqualTo("Lookup Foundation");
        }
    }

    [Test]
    [Arguments(2026, InstallationMode.SingleUser, @"%AppDataFolder%\Autodesk\Revit\Addins")]
    [Arguments(2026, InstallationMode.MultiUser, @"%CommonAppDataFolder%\Autodesk\Revit\Addins")]
    [Arguments(2027, InstallationMode.SingleUser, @"%AppDataFolder%\Autodesk\Revit\Addins")]
    [Arguments(2027, InstallationMode.MultiUser, @"%ProgramFiles%\Autodesk\Revit\Addins")]
    public async Task CreateFeatureLayout_VersionOfRevit_InstallsToAddinsFolder(int revitVersion, InstallationMode mode, string addinsFolder)
    {
        // Arrange
        var manifest = CreateManifest(revitVersion, $"{revitVersion}.0.4");
        var scope = mode is InstallationMode.SingleUser ? InstallScope.perUser : InstallScope.perMachine;

        // Act
        var directory = manifest.CreateFeatureLayout(_contentRoot, scope, new MediaLayout(manifest));

        // Assert
        await Assert.That(GetPath(directory)).IsEqualTo($@"{addinsFolder}\{revitVersion}");
    }

    [Test]
    public async Task CreatePackageLayout_PublishedAddin_AssignsFilesToFeatureOfVersion()
    {
        // Act
        var project = CreateManifest(2027, "2027.0.4").CreatePackageLayout(_contentRoot, InstallationMode.SingleUser);

        // Assert
        var features = project.AllFiles
            .SelectMany(file => file.ActualFeatures)
            .Distinct()
            .ToArray();

        await Assert.That(features).HasSingleItem();
        await Assert.That(features[0].Name).IsEqualTo("2027");
        await Assert.That(features[0].Description).IsEqualTo("Install add-in for Revit 2027");
        await Assert.That(features[0].ConfigurableDir).IsEqualTo("INSTALL2027");
    }

    [Test]
    public async Task CreatePackageLayout_PublishedAddin_ContainsSelectedFilesInCabinetsOfRoles()
    {
        // Act
        var project = CreateManifest(2027, "2027.0.4").CreatePackageLayout(_contentRoot, InstallationMode.SingleUser);

        // Assert
        var files = project.AllFiles.Select(file => $"{file.AttributesDefinition}: {Path.GetRelativePath(_contentRoot.FullName, file.Name).Replace('\\', '/')}");

        await Assert.That(files).IsEquivalentTo(
        [
            "DiskId=1: publish/RevitLookup/RevitLookup.dll",
            "DiskId=1: publish/RevitLookup/Desktop/RevitLookup.Desktop.exe",
            "DiskId=2: publish/RevitLookup.addin"
        ]);

        await Assert.That(project.Media.Select(media => $"{media.Id}: {media.Cabinet}")).IsEquivalentTo(["1: payload.cab", "2: addin.cab"]);
    }

    [Test]
    public async Task CreatePackageLayout_FolderWithoutSelectedFiles_IsNotInstalled()
    {
        // Act
        var project = CreateManifest(2027, "2027.0.4").CreatePackageLayout(_contentRoot, InstallationMode.SingleUser);

        // Assert
        await Assert.That(project.AllDirs.Select(directory => directory.Name)).DoesNotContain("Symbols");
    }

    [Test]
    public async Task CreatePackageLayout_FileSetWithoutFiles_ThrowsInvalidDataException()
    {
        // Arrange
        System.IO.File.Delete(Path.Combine(_contentRoot.FullName, "publish", "RevitLookup.addin"));

        // Act and Assert
        await Assert.That(() => CreateManifest(2027, "2027.0.4").CreatePackageLayout(_contentRoot, InstallationMode.SingleUser)).Throws<InvalidDataException>();
    }

    private static InstallerManifest CreateManifest(int revitVersion, string version)
    {
        return new InstallerManifest
        {
            RevitVersion = revitVersion,
            Version = version,
            UpgradeCode = new Guid(UpgradeCode),
            OutputDirectory = "output",
            Files =
            [
                new InstallerManifest.FileSet
                {
                    Role = FileSetRoles.Payload,
                    BasePath = "publish",
                    Include = ["**"],
                    Exclude = ["**/*.addin", "**/*.pdb"]
                },
                new InstallerManifest.FileSet
                {
                    Role = FileSetRoles.AddinManifest,
                    BasePath = "publish",
                    Include = ["**/*.addin"]
                }
            ]
        };
    }

    private static string GetPath(Dir directory)
    {
        return directory.Dirs.Length == 0 ? directory.Name : $@"{directory.Name}\{GetPath(directory.Dirs[0])}";
    }
}
