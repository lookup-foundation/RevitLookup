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

using Installer.Msi.Abstractions.Manifest;

namespace Installer.Msi.Tests;

/// <summary>
///     Represents the published files of RevitLookup in a temporary folder, and the packages that the installer project creates from them.
/// </summary>
/// <remarks>The upgrade codes differ from the codes of the release. A test package never replaces an installed RevitLookup.</remarks>
internal sealed class PackageContent : IDisposable
{
    private static readonly Dictionary<int, Guid> UpgradeCodes = new()
    {
        [2026] = new Guid("5B0F6C5E-1E0C-4C53-8C3B-5B8D8C0E2026"),
        [2027] = new Guid("5B0F6C5E-1E0C-4C53-8C3B-5B8D8C0E2027")
    };

    /// <summary>
    ///     Gets the folder of the files, the manifests, and the packages.
    /// </summary>
    public DirectoryInfo Root { get; } = Directory.CreateTempSubdirectory("Installer.Msi.Tests");

    /// <summary>
    ///     Gets the upgrade code of the test packages for a version of Revit.
    /// </summary>
    public static Guid GetUpgradeCode(int revitVersion)
    {
        return UpgradeCodes[revitVersion];
    }

    /// <summary>
    ///     Writes the published files of a version and creates the manifest of its packages.
    /// </summary>
    /// <param name="version">The version of RevitLookup, whose first number is the version of Revit.</param>
    /// <param name="hasLauncher"><see langword="true" /> to add the launcher of the command line; otherwise, <see langword="false" />.</param>
    /// <returns>The manifest, whose paths are relative to <see cref="Root" />.</returns>
    /// <remarks>The assembly of the add-in contains the version as text.</remarks>
    public InstallerManifest CreateManifest(string version, bool hasLauncher = true)
    {
        var revitVersion = int.Parse(version.Split('.')[0]);
        var publishPath = $"publish-{version}";

        WriteFile($"{publishPath}/RevitLookup.addin", version);
        WriteFile($"{publishPath}/RevitLookup/RevitLookup.dll", version);
        WriteFile($"{publishPath}/RevitLookup/RevitLookup.pdb", version);
        WriteFile($"{publishPath}/RevitLookup/Desktop/RevitLookup.Desktop.exe", version);
        WriteFile($"{publishPath}/RevitLookup/Cli/RevitLookup.Cli.exe", version);
        WriteFile($"{publishPath}/RevitLookup/Symbols/RevitLookup.pdb", version);
        WriteFile("launcher/revitlookup.exe", "launcher");

        var files = new List<InstallerManifest.FileSet>
        {
            new()
            {
                Role = FileSetRoles.Payload,
                BasePath = publishPath,
                Include = ["**"],
                Exclude = ["**/*.addin", "**/*.pdb"]
            },
            new()
            {
                Role = FileSetRoles.AddinManifest,
                BasePath = publishPath,
                Include = ["**/*.addin"]
            }
        };

        if (hasLauncher)
        {
            files.Insert(1, new InstallerManifest.FileSet
            {
                Role = FileSetRoles.Launcher,
                BasePath = "launcher",
                Include = ["revitlookup.exe"]
            });
        }

        return new InstallerManifest
        {
            RevitVersion = revitVersion,
            Version = version,
            UpgradeCode = UpgradeCodes[revitVersion],
            OutputDirectory = Root.FullName,
            CustomActionsLibrary = "Installer.Msi.CustomActions.dll",
            Files = files
        };
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Root.Delete(recursive: true);
    }

    private void WriteFile(string path, string content)
    {
        var file = new FileInfo(Path.Combine(Root.FullName, path));
        file.Directory!.Create();
        File.WriteAllText(file.FullName, content);
    }
}
