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

using Microsoft.Extensions.Options;
using RevitLookup.Desktop.Settings.CommandLine;
using RevitLookup.ServiceDefaults.Folders;
using TUnit.Assertions.Enums;
using TUnit.Core.Enums;

namespace RevitLookup.Desktop.Tests.Settings.CommandLine;

internal sealed class LauncherFoldersTests
{
    [Test]
    [Arguments(true, true, "User")]
    [Arguments(false, true, "Computer")]
    [Arguments(false, false, null)]
    public async Task FindLauncher_TwoInstallations_ReturnsLauncherOfUserFirst(bool isInstalledForUser, bool isInstalledForComputer, string? expectedFolder, CancellationToken cancellationToken)
    {
        // Arrange
        var root = Directory.CreateTempSubdirectory("RevitLookup.Desktop.Tests");
        var (userPath, computerPath) = (Path.Combine(root.FullName, "User"), Path.Combine(root.FullName, "Computer"));
        var fileName = OperatingSystem.IsWindows() ? "revitlookup.exe" : "revitlookup";
        foreach (var (path, isInstalled) in new[] { (userPath, isInstalledForUser), (computerPath, isInstalledForComputer) })
        {
            if (isInstalled)
            {
                Directory.CreateDirectory(path);
                await File.WriteAllTextAsync(Path.Combine(path, fileName), string.Empty, cancellationToken);
            }
        }

        // Act
        var launcherPath = new LauncherFolders([userPath, computerPath]).FindLauncher();
        root.Delete(recursive: true);

        // Assert
        await Assert.That(launcherPath).IsEqualTo(expectedFolder is null ? null : Path.Combine(root.FullName, expectedFolder, fileName));
    }

    [Test]
    [RunOn(OS.Windows)]
    public async Task Paths_Release_ReturnsFoldersOfInstaller()
    {
        // Act
        var folders = new LauncherFolders(Options.Create(new ProductFolderOptions()));

        // Assert
        await Assert.That(folders.Paths).IsEquivalentTo(
        [
            Environment.ExpandEnvironmentVariables(@"%LocalAppData%\Programs\LookupFoundation\RevitLookup"),
            Environment.ExpandEnvironmentVariables(@"%ProgramFiles%\LookupFoundation\RevitLookup")
        ], CollectionOrdering.Matching);
    }
}
