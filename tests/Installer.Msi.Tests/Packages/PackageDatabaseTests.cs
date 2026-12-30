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
using RevitLookup.Launcher.Versions;

namespace Installer.Msi.Tests.Packages;

[RequiresPackageTools]
[ClassDataSource<CreatedPackages>(Shared = SharedType.PerClass)]
internal sealed class PackageDatabaseTests(CreatedPackages packages)
{
    /// <summary>
    ///     The <see href="https://learn.microsoft.com/windows/win32/msi/feature-table">attribute</see> of a feature that a person cannot turn off.
    /// </summary>
    private const int DisallowAbsent = 16;

    /// <summary>
    ///     The <see href="https://learn.microsoft.com/windows/win32/msi/upgrade-table">attribute</see> of an upgrade that preserves the selection of the features.
    /// </summary>
    private const int MigrateFeatures = 1;

    private const string LauncherComponentQuery = "SELECT `Component`.`Component`, `Component`.`ComponentId` FROM `Component`, `File` WHERE `Component`.`Component` = `File`.`Component_` AND `Component`.`Directory_` = 'LAUNCHERFOLDER'";
    private const string PathComponentQuery = "SELECT `Component`.`Component`, `Component`.`ComponentId` FROM `Component`, `Environment` WHERE `Component`.`Component` = `Environment`.`Component_`";

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task Feature_Package_ContainsAddinAndOptionalCommandLine(InstallationMode mode)
    {
        // Act
        var features = packages
            .Read(2027, mode, "SELECT `Feature`, `Feature_Parent`, `Title`, `Description`, `Level`, `Attributes` FROM `Feature`")
            .ToDictionary(row => row[0]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(features.Keys).IsEquivalentTo(["RevitLookup", "CommandLine"]);
            await Assert.That(features["RevitLookup"][1..5]).IsEquivalentTo(["", "RevitLookup for Revit 2027", "Installs the add-in and its window", "1"]);
            await Assert.That(features["CommandLine"][1..5]).IsEquivalentTo(["RevitLookup", "Command line", "Adds the revitlookup command to PATH", "1"]);
            await Assert.That(int.Parse(features["RevitLookup"][5]) & DisallowAbsent).IsEqualTo(DisallowAbsent);
            await Assert.That(int.Parse(features["CommandLine"][5]) & DisallowAbsent).IsEqualTo(0);
        }
    }

    [Test]
    [Arguments(InstallationMode.SingleUser, LauncherComponentQuery, "RevitLookup")]
    [Arguments(InstallationMode.MultiUser, LauncherComponentQuery, "RevitLookup")]
    [Arguments(InstallationMode.SingleUser, PathComponentQuery, "CommandLine")]
    [Arguments(InstallationMode.MultiUser, PathComponentQuery, "CommandLine")]
    public async Task FeatureComponents_LauncherAndPath_BelongToSeparateFeatures(InstallationMode mode, string componentQuery, string expectedFeature)
    {
        // Arrange
        var component = packages.Read(2027, mode, componentQuery).Single()[0];

        // Act
        var features = packages.Read(2027, mode, $"SELECT `Feature_` FROM `FeatureComponents` WHERE `Component_` = '{component}'");

        // Assert
        await Assert.That(features.Select(row => row[0])).IsEquivalentTo([expectedFeature]);
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task Component_TwoVersionsOfRevit_ShareOnlyLauncherAndPath(InstallationMode mode)
    {
        // Act
        var components2026 = packages.Read(2026, mode, "SELECT `ComponentId` FROM `Component`").Select(row => row[0]);
        var components2027 = packages.Read(2027, mode, "SELECT `ComponentId` FROM `Component`").Select(row => row[0]);

        // Assert
        var launcher = packages.Read(2027, mode, LauncherComponentQuery).Single()[1];
        var path = packages.Read(2027, mode, PathComponentQuery).Single()[1];

        await Assert.That(components2026.Intersect(components2027)).IsEquivalentTo([launcher, path]);
    }

    [Test]
    [Arguments(LauncherComponentQuery)]
    [Arguments(PathComponentQuery)]
    public async Task Component_TwoInstallationModes_HaveDifferentLaunchers(string componentQuery)
    {
        // Act
        var singleUser = packages.Read(2027, InstallationMode.SingleUser, componentQuery).Single()[1];
        var multiUser = packages.Read(2027, InstallationMode.MultiUser, componentQuery).Single()[1];

        // Assert
        await Assert.That(singleUser).IsNotEqualTo(multiUser).Because("the launchers are in different folders, and a component has one folder");
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task Registry_TwoVersionsOfRevit_HaveSeparateValueForEachComponent(InstallationMode mode)
    {
        // Act
        var values = new[] { 2026, 2027 }
            .SelectMany(revitVersion => packages.Read(revitVersion, mode, "SELECT `Registry`.`Key`, `Registry`.`Name`, `Component`.`ComponentId` FROM `Registry`, `Component` WHERE `Registry`.`Component_` = `Component`.`Component`"))
            .Select(row => (Value: $@"{row[0]}\{row[1]}", ComponentId: row[2]))
            .Distinct()
            .ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(values).IsNotEmpty();
            await Assert.That(values.Select(value => value.Value)).HasDistinctItems();
            await Assert.That(values).All(value => value.Value.StartsWith(@"Software\LookupFoundation\RevitLookup\", StringComparison.Ordinal));
        }
    }

    [Test]
    [Arguments(InstallationMode.SingleUser, "1")]
    [Arguments(InstallationMode.MultiUser, "2")]
    public async Task Registry_CommandLine_RegistersVersionForLauncher(InstallationMode mode, string root)
    {
        // Arrange
        var program = packages
            .Read(2027, mode, "SELECT `File`, `Component_`, `FileName` FROM `File`")
            .Single(row => row[2].EndsWith("RevitLookup.Cli.exe", StringComparison.Ordinal));

        // Act
        var values = packages
            .Read(2027, mode, "SELECT `Root`, `Key`, `Name`, `Value`, `Component_` FROM `Registry`")
            .Where(row => row[1] == InstalledVersions.RegistryPath)
            .ToArray();

        // Assert
        await Assert.That(values).HasSingleItem();
        await Assert.That(values[0]).IsEquivalentTo([root, InstalledVersions.RegistryPath, "2027", $"[#{program[0]}]", program[1]]).Because("1 is the registry of the user, 2 is the registry of the computer, and the reference to the file becomes its path");
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task Upgrade_Package_PreservesFeaturesOfInstalledVersion(InstallationMode mode)
    {
        // Act
        var upgrades = packages
            .Read(2027, mode, "SELECT `UpgradeCode`, `Attributes`, `ActionProperty` FROM `Upgrade`")
            .ToDictionary(row => row[2]);

        // Assert
        var installedVersion = upgrades["WIX_UPGRADE_DETECTED"];
        using (Assert.Multiple())
        {
            await Assert.That(new Guid(installedVersion[0])).IsEqualTo(PackageContent.GetUpgradeCode(2027));
            await Assert.That(int.Parse(installedVersion[1]) & MigrateFeatures).IsEqualTo(MigrateFeatures);
        }
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task Property_Package_SuppressesRestart(InstallationMode mode)
    {
        // Act
        var values = packages.Read(2027, mode, "SELECT `Value` FROM `Property` WHERE `Property` = 'REBOOT'");

        // Assert
        await Assert.That(values.Select(row => row[0])).IsEquivalentTo(["ReallySuppress"]);
    }

    [Test]
    [Arguments(InstallationMode.SingleUser, "=-PATH")]
    [Arguments(InstallationMode.MultiUser, "=-*PATH")]
    public async Task Environment_Launcher_AddsFolderToPathUntilRemoval(InstallationMode mode, string name)
    {
        // Act
        var variables = packages.Read(2027, mode, "SELECT `Name`, `Value`, `Component_` FROM `Environment`");

        // Assert
        var component = packages.Read(2027, mode, PathComponentQuery).Single()[0];

        await Assert.That(variables).HasSingleItem();
        await Assert.That(variables[0]).IsEquivalentTo([name, "[~];[LAUNCHERFOLDER]", component]).Because("'=' sets the variable, '-' removes it with the component, and '*' selects the variable of the computer");
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task File_Package_InstallsAddinManifestLast(InstallationMode mode)
    {
        // Act
        var files = packages
            .Read(2027, mode, "SELECT `FileName`, `Sequence` FROM `File`")
            .OrderBy(row => int.Parse(row[1]))
            .Select(row => row[0].Split('|')[^1])
            .ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(files).IsEquivalentTo(["RevitLookup.dll", "RevitLookup.Desktop.exe", "RevitLookup.Cli.exe", "revitlookup.exe", "RevitLookup.addin"]);
            await Assert.That(files[^1]).IsEqualTo("RevitLookup.addin");
        }
    }

    [Test]
    [Arguments(InstallationMode.SingleUser)]
    [Arguments(InstallationMode.MultiUser)]
    public async Task InstallExecuteSequence_CustomActions_RunBeforeReplacementOfFiles(InstallationMode mode)
    {
        // Arrange
        string[] actions = ["CheckRunningRevit", "InstallValidate", "InstallInitialize", "EndRunningApplications", "InstallExecute", "RemoveExistingProducts", "InstallFiles", "InstallFinalize"];

        // Act
        var sequence = packages
            .Read(2027, mode, "SELECT `Action`, `Sequence` FROM `InstallExecuteSequence`")
            .Where(row => actions.Contains(row[0]))
            .OrderBy(row => int.Parse(row[1]))
            .Select(row => row[0]);

        // Assert
        await Assert.That(string.Join(' ', sequence)).IsEqualTo(string.Join(' ', actions));
    }
}
