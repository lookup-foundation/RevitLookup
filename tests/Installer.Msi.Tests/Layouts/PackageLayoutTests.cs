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
using Installer.Msi.Layouts;
using WixSharp;

namespace Installer.Msi.Tests.Layouts;

internal sealed class PackageLayoutTests
{
    private readonly PackageContent _content = new();

    [After(Test)]
    public void DeleteContent()
    {
        _content.Dispose();
    }

    [Test]
    [Arguments(InstallationMode.SingleUser, InstallScope.perUser, "RevitLookup-2027.0.4-SingleUser")]
    [Arguments(InstallationMode.MultiUser, InstallScope.perMachine, "RevitLookup-2027.0.4-MultiUser")]
    public async Task CreatePackageLayout_InstallationMode_HasIdentityOfVersion(InstallationMode mode, InstallScope scope, string fileName)
    {
        // Act
        var project = _content.CreateManifest("2027.0.4").CreatePackageLayout(_content.Root, mode);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(project.OutFileName).IsEqualTo(fileName);
            await Assert.That(project.Name).IsEqualTo("RevitLookup for Revit 2027");
            await Assert.That(project.UpgradeCode).IsEqualTo(PackageContent.GetUpgradeCode(2027));
            await Assert.That(project.Version).IsEqualTo(new Version(27, 0, 4));
            await Assert.That(project.Scope).IsEqualTo(scope);
            await Assert.That(project.ControlPanelInfo.Manufacturer).IsEqualTo("Lookup Foundation");
        }
    }

    [Test]
    [Arguments("2026.1.4", InstallationMode.SingleUser, @"%AppDataFolder%\Autodesk\Revit\Addins\2026", @"%LocalAppDataFolder%\Programs\LookupFoundation\RevitLookup")]
    [Arguments("2026.1.4", InstallationMode.MultiUser, @"%CommonAppDataFolder%\Autodesk\Revit\Addins\2026", @"%ProgramFiles%\LookupFoundation\RevitLookup")]
    [Arguments("2027.0.4", InstallationMode.SingleUser, @"%AppDataFolder%\Autodesk\Revit\Addins\2027", @"%LocalAppDataFolder%\Programs\LookupFoundation\RevitLookup")]
    [Arguments("2027.0.4", InstallationMode.MultiUser, @"%ProgramFiles%\Autodesk\Revit\Addins\2027", @"%ProgramFiles%\LookupFoundation\RevitLookup")]
    public async Task CreateFeatureLayout_VersionOfRevit_InstallsToFoldersOfScope(string version, InstallationMode mode, string addinFolder, string launcherFolder)
    {
        // Arrange
        var manifest = _content.CreateManifest(version);
        var scope = mode is InstallationMode.SingleUser ? InstallScope.perUser : InstallScope.perMachine;

        // Act
        var directories = manifest.CreateFeatureLayout(_content.Root, scope, new MediaLayout(manifest));

        // Assert
        await Assert.That(directories.Select(GetPath)).IsEquivalentTo([addinFolder, launcherFolder]);
    }

    [Test]
    public async Task CreatePackageLayout_Launcher_IsOptionalFeatureOfAddin()
    {
        // Act
        var project = _content.CreateManifest("2027.0.4").CreatePackageLayout(_content.Root, InstallationMode.SingleUser);

        // Assert
        var addinFeature = GetFeature(project, "RevitLookup.dll");
        var commandLineFeature = GetFeature(project, "revitlookup.exe");
        using (Assert.Multiple())
        {
            await Assert.That(addinFeature.Id).IsEqualTo("RevitLookup");
            await Assert.That(addinFeature.Name).IsEqualTo("RevitLookup for Revit 2027");
            await Assert.That(addinFeature.Description).IsEqualTo("Installs the add-in and its window");
            await Assert.That(addinFeature.AllowChange).IsFalse();
            await Assert.That(addinFeature.Children).IsEquivalentTo([commandLineFeature]);
            await Assert.That(commandLineFeature.Id).IsEqualTo("CommandLine");
            await Assert.That(commandLineFeature.Name).IsEqualTo("Command line and MCP server");
            await Assert.That(commandLineFeature.Description).IsEqualTo("Adds the revitlookup command to PATH");
            await Assert.That(commandLineFeature.AllowChange).IsTrue();
            await Assert.That(commandLineFeature.IsEnabled).IsTrue();
        }
    }

    [Test]
    public async Task CreatePackageLayout_ManifestWithoutLauncher_HasOnlyAddin()
    {
        // Act
        var project = _content.CreateManifest("2027.0.4", hasLauncher: false).CreatePackageLayout(_content.Root, InstallationMode.SingleUser);

        // Assert
        await Assert.That(project.Dirs).HasSingleItem();
        await Assert.That(GetFeature(project, "RevitLookup.dll").Children).IsEmpty();
    }

    [Test]
    public async Task CreatePackageLayout_PublishedAddin_ContainsSelectedFilesInCabinetsOfRoles()
    {
        // Act
        var project = _content.CreateManifest("2027.0.4").CreatePackageLayout(_content.Root, InstallationMode.SingleUser);

        // Assert
        var files = project.AllFiles.Select(file => $"{file.AttributesDefinition}: {Path.GetRelativePath(_content.Root.FullName, file.Name).Replace('\\', '/')}");

        await Assert.That(files).IsEquivalentTo(
        [
            "DiskId=1: publish-2027.0.4/RevitLookup/RevitLookup.dll",
            "DiskId=1: publish-2027.0.4/RevitLookup/Desktop/RevitLookup.Desktop.exe",
            "DiskId=1: publish-2027.0.4/RevitLookup/Cli/RevitLookup.Cli.exe",
            "DiskId=2: launcher/revitlookup.exe",
            "DiskId=3: publish-2027.0.4/RevitLookup.addin"
        ]);

        await Assert.That(project.Media.Select(media => $"{media.Id}: {media.Cabinet}")).IsEquivalentTo(["1: payload.cab", "2: launcher.cab", "3: addin.cab"]);
    }

    [Test]
    public async Task CreatePackageLayout_FolderWithoutSelectedFiles_IsNotInstalled()
    {
        // Act
        var project = _content.CreateManifest("2027.0.4").CreatePackageLayout(_content.Root, InstallationMode.SingleUser);

        // Assert
        await Assert.That(project.AllDirs.Select(directory => directory.Name)).DoesNotContain("Symbols");
    }

    [Test]
    public async Task CreatePackageLayout_FileSetWithoutFiles_ThrowsInvalidDataException()
    {
        // Arrange
        var manifest = _content.CreateManifest("2027.0.4");
        System.IO.File.Delete(Path.Combine(_content.Root.FullName, "publish-2027.0.4", "RevitLookup.addin"));

        // Act and Assert
        await Assert.That(() => manifest.CreatePackageLayout(_content.Root, InstallationMode.SingleUser)).Throws<InvalidDataException>();
    }

    private static Feature GetFeature(Project project, string fileName)
    {
        return project.AllFiles
            .Single(file => Path.GetFileName(file.Name) == fileName)
            .ActualFeatures
            .Single();
    }

    private static string GetPath(Dir directory)
    {
        return directory.Dirs.Length == 0 ? directory.Name : $@"{directory.Name}\{GetPath(directory.Dirs[0])}";
    }
}
