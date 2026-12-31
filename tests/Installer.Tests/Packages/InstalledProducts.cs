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
using Installer.Msi.Abstractions.Installation;

namespace Installer.Tests.Packages;

internal sealed class InstalledProducts : IAsyncDisposable
{
    // https://learn.microsoft.com/windows/win32/msi/error-codes
    public const int RestartRequired = 3010;
    private const int Success = 0;
    private const int InstallFailure = 1603;

    private readonly InstallationMode _mode;
    private readonly List<string> _packages = [];
    private readonly List<Process> _programs = [];

    private InstalledProducts(InstallationMode mode)
    {
        _mode = mode;
    }

    public string LauncherPath => Path.Combine(LauncherFolder, "revitlookup.exe");

    public int LauncherPathEntries
    {
        get
        {
            var target = _mode is InstallationMode.SingleUser ? EnvironmentVariableTarget.User : EnvironmentVariableTarget.Machine;
            var entries = Environment.GetEnvironmentVariable("PATH", target)?.Split(';') ?? [];

            return entries.Count(entry => string.Equals(Path.TrimEndingDirectorySeparator(entry), LauncherFolder, StringComparison.OrdinalIgnoreCase));
        }
    }

    public string CompanyFolder => _mode is InstallationMode.SingleUser
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "LookupFoundation")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "LookupFoundation");

    private string LauncherFolder => Path.Combine(CompanyFolder, "RevitLookup");

    public static InstalledProducts Create(InstallationMode mode)
    {
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true")
        {
            throw new InvalidOperationException("The test deletes the installed RevitLookup. It runs only on a runner of GitHub Actions.");
        }

        var products = new InstalledProducts(mode);
        if (Directory.Exists(products.CompanyFolder))
        {
            Directory.Delete(products.CompanyFolder, recursive: true);
        }

        foreach (var revitVersion in new[] { 2026, 2027 })
        {
            var addinDirectory = new DirectoryInfo(products.GetAddinPath(revitVersion, "RevitLookup"));
            if (addinDirectory.Exists)
            {
                addinDirectory.Delete(recursive: true);
            }

            var addinManifest = new FileInfo(products.GetAddinPath(revitVersion, "RevitLookup.addin"));
            if (addinManifest.Exists)
            {
                addinManifest.Delete();
            }
        }

        return products;
    }

    public string GetAddinPath(int revitVersion, params ReadOnlySpan<string> path)
    {
        var root = (_mode, revitVersion) switch
        {
            (InstallationMode.SingleUser, _) => Environment.SpecialFolder.ApplicationData,
            (_, >= 2027) => Environment.SpecialFolder.ProgramFiles,
            _ => Environment.SpecialFolder.CommonApplicationData
        };

        return Path.Combine([Environment.GetFolderPath(root), "Autodesk", "Revit", "Addins", revitVersion.ToString(), .. path]);
    }

    public Process StartProgram(string path)
    {
        var program = TestPrograms.Start(path);
        _programs.Add(program);

        return program;
    }

    public async Task InstallAsync(string package, CancellationToken cancellationToken, string? replacedPackage = null, string? features = null)
    {
        await RunAsync(["/i", package, .. features is null ? Array.Empty<string>() : [$"ADDLOCAL={features}"]], [Success], cancellationToken);

        _packages.Add(package);
        if (replacedPackage is not null)
        {
            _packages.Remove(replacedPackage);
        }
    }

    public async Task<int> InstallOverRunningProgramAsync(string package, string replacedPackage, CancellationToken cancellationToken)
    {
        var (exitCode, _) = await RunAsync(["/i", package], [Success, RestartRequired], cancellationToken);

        _packages.Add(package);
        _packages.Remove(replacedPackage);

        return exitCode;
    }

    public async Task<string> FailInstallationAsync(string package, CancellationToken cancellationToken)
    {
        var (_, log) = await RunAsync(["/i", package], [InstallFailure], cancellationToken);
        return log;
    }

    public async Task UninstallAsync(string package, CancellationToken cancellationToken)
    {
        _packages.Remove(package);
        await RunAsync(["/x", package], [Success], cancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        foreach (var program in _programs)
        {
            program.Kill();
            await program.WaitForExitAsync(CancellationToken.None);
            program.Dispose();
        }

        foreach (var package in _packages.ToArray())
        {
            await UninstallAsync(package, CancellationToken.None);
        }
    }

    private static async Task<(int ExitCode, string Log)> RunAsync(string[] arguments, int[] expectedExitCodes, CancellationToken cancellationToken)
    {
        var logPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.log");
        using var process = Process.Start(Path.Combine(Environment.SystemDirectory, "msiexec.exe"), [.. arguments, "/quiet", "/norestart", "/L*v", logPath]);
        await process.WaitForExitAsync(cancellationToken);

        var log = await File.ReadAllTextAsync(logPath, cancellationToken);
        File.Delete(logPath);

        return expectedExitCodes.Contains(process.ExitCode)
            ? (process.ExitCode, log)
            : throw new InvalidOperationException($"Windows Installer returned {process.ExitCode} for '{string.Join(' ', arguments)}'. The test expects {string.Join(" or ", expectedExitCodes)}. {log}");
    }
}
