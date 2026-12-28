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

using System.Diagnostics;
using System.Text.Json;
using Installer.Msi.Abstractions.Installation;
using Installer.Msi.Abstractions.Manifest;
using Installer.Msi.Abstractions.Serialization;

namespace Installer.Msi.Tests;

/// <summary>
///     Represents the published files of RevitLookup in a temporary folder, and the packages that the installer project creates from them.
/// </summary>
/// <remarks>By default, the upgrade codes differ from the codes of the release, because a test package must not replace an installed RevitLookup.</remarks>
internal sealed class PackageContent : IDisposable
{
    /// <summary>
    ///     The environment variable that contains the path to the library of the custom actions.
    /// </summary>
    /// <remarks>The build pipeline sets the variable for the tests that create a package.</remarks>
    public const string CustomActionsVariable = "REVITLOOKUP_TEST_CUSTOM_ACTIONS";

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
    /// <remarks>The assembly of the add-in contains the version as text. On Windows, the executable of the command line is a copy of <c>cmd.exe</c>, which a test can start.</remarks>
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

        if (OperatingSystem.IsWindows())
        {
            TestPrograms.Copy(Path.Combine(Root.FullName, publishPath, "RevitLookup", "Cli", "RevitLookup.Cli.exe"));
        }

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
            CustomActionsLibrary = Environment.GetEnvironmentVariable(CustomActionsVariable) ?? "Installer.Msi.CustomActions.dll",
            Files = files
        };
    }

    /// <summary>
    ///     Creates the packages of a version for both installation modes with the executable of the installer project.
    /// </summary>
    /// <param name="version">The version of RevitLookup, whose first number is the version of Revit.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="launcher">The path to the executable that replaces the text file of the launcher.</param>
    /// <param name="library">The path to the assembly that the package installs as <c>RevitLookup.Library.dll</c>.</param>
    /// <param name="upgradeCode">The upgrade code of the installed product that the package replaces, or <see langword="null" /> to use the upgrade code of the test packages.</param>
    /// <returns>
    ///     A task that represents the asynchronous creation of the packages.
    ///     The task result contains the paths to the packages.
    /// </returns>
    /// <exception cref="InvalidOperationException">The executable created no packages.</exception>
    public async Task<Dictionary<InstallationMode, string>> CreatePackagesAsync(string version, CancellationToken cancellationToken, string? launcher = null, string? library = null, Guid? upgradeCode = null)
    {
        var manifest = CreateManifest(version);
        if (upgradeCode is not null)
        {
            manifest = manifest with { UpgradeCode = upgradeCode.Value };
        }

        if (launcher is not null)
        {
            File.Copy(launcher, Path.Combine(Root.FullName, "launcher", "revitlookup.exe"), overwrite: true);
        }

        if (library is not null)
        {
            File.Copy(library, Path.Combine(Root.FullName, $"publish-{version}", "RevitLookup", "RevitLookup.Library.dll"));
        }

        var manifestPath = Path.Combine(Root.FullName, $"{version}.json");
        await File.WriteAllTextAsync(manifestPath, JsonSerializer.Serialize(manifest, InstallerJsonContext.Default.InstallerManifest), cancellationToken);

        using var process = Process.Start(new ProcessStartInfo(Path.Combine(AppContext.BaseDirectory, "Installer.Msi.exe"), [manifestPath])
        {
            WorkingDirectory = Root.FullName,
            RedirectStandardOutput = true
        })!;

        var output = await process.StandardOutput.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        var packages = Enum
            .GetValues<InstallationMode>()
            .ToDictionary(mode => mode, mode => Path.Combine(Root.FullName, manifest.GetPackageFileName(mode)));

        return packages.Values.All(File.Exists)
            ? packages
            : throw new InvalidOperationException($"Installer.Msi created no packages and returned {process.ExitCode}. {output}");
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
