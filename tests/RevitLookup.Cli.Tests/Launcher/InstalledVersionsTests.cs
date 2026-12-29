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

using System.Runtime.Versioning;
using Microsoft.Win32;
using RevitLookup.Launcher.Versions;
using TUnit.Assertions.Enums;
using TUnit.Core.Enums;

namespace RevitLookup.Cli.Tests.Launcher;

internal sealed class InstalledVersionsTests
{
    [Test]
    public async Task Order_VersionOfUserAndComputer_ReturnsLatestFirstAndUserOnce()
    {
        // Arrange
        InstalledVersion[] versions = [new("2025", "user"), new("2024", "computer"), new("2027", "computer"), new("2025", "computer")];

        // Act
        var installedVersions = InstalledVersions.Order(versions);

        // Assert
        await Assert.That(installedVersions).IsEquivalentTo([new InstalledVersion("2027", "computer"), new InstalledVersion("2025", "user"), new InstalledVersion("2024", "computer")], CollectionOrdering.Matching);
    }

    [Test]
    [RunOn(OS.Windows)]
    [SupportedOSPlatform("windows")]
    public async Task Read_RegistryKey_ReturnsValueOfEachVersion()
    {
        // Arrange
        var path = $@"{InstalledVersions.RegistryPath}.Tests.{Guid.NewGuid():N}";
        var missingVersions = InstalledVersions.Read(Registry.CurrentUser, path);
        using (var key = Registry.CurrentUser.CreateSubKey(path))
        {
            key.SetValue("2025", @"C:\2025\RevitLookup.Cli.exe");
            key.SetValue("2027", @"C:\2027\RevitLookup.Cli.exe");
        }

        // Act
        IReadOnlyList<InstalledVersion> versions;
        try
        {
            versions = InstalledVersions.Read(Registry.CurrentUser, path);
        }
        finally
        {
            Registry.CurrentUser.DeleteSubKey(path);
        }

        // Assert
        await Assert.That(missingVersions).IsEmpty();
        await Assert.That(versions).IsEquivalentTo([new InstalledVersion("2025", @"C:\2025\RevitLookup.Cli.exe"), new InstalledVersion("2027", @"C:\2027\RevitLookup.Cli.exe")]);
    }
}
