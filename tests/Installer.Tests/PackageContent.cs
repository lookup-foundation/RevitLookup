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

namespace Installer.Tests;

internal sealed class PackageContent : IDisposable
{
    public const string CustomActionsVariable = "REVITLOOKUP_TEST_CUSTOM_ACTIONS";

    // A package with the upgrade code of the release replaces the installed RevitLookup
    private static readonly Dictionary<int, Guid> UpgradeCodes = new()
    {
        [2026] = new Guid("5B0F6C5E-1E0C-4C53-8C3B-5B8D8C0E2026"),
        [2027] = new Guid("5B0F6C5E-1E0C-4C53-8C3B-5B8D8C0E2027")
    };

    public DirectoryInfo Root { get; } = Directory.CreateTempSubdirectory("Installer.Tests");

    public static Guid GetUpgradeCode(int revitVersion)
    {
        return UpgradeCodes[revitVersion];
    }

    public InstallerManifest CreateManifest(string version, bool hasLauncher = true)
    {
        var revitVersion = int.Parse(version.Split('.')[0]);
        var publishPath = $"publish-{version}";

        WriteFile($"{publishPath}/RevitLookup.addin", version);
        WriteFile($"{publishPath}/RevitLookup/RevitLookup.dll", version);
        WriteFile($"{publishPath}/RevitLookup/RevitLookup.pdb", version);
        WriteFile($"{publishPath}/RevitLookup/Desktop/RevitLookup.Desktop.exe", version);
        WriteFile($"{publishPath}/RevitLookup/Cli/RevitLookup.Cli.exe", version);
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
