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

namespace Installer.Msi.Tests.Packages;

/// <summary>
///     Represents the computer whose products a test changes with Windows Installer.
/// </summary>
/// <param name="mode">The installation mode of the packages.</param>
/// <remarks>Disposing the object uninstalls the packages that the test didn't uninstall.</remarks>
internal sealed class InstalledProducts(InstallationMode mode) : IAsyncDisposable
{
    /// <summary>
    ///     The <see href="https://learn.microsoft.com/windows/win32/msi/error-codes">exit code</see> of an installation that stopped with an error and changed nothing.
    /// </summary>
    public const int InstallFailure = 1603;

    private readonly List<string> _packages = [];

    /// <summary>
    ///     Gets the path to the launcher of the command line.
    /// </summary>
    public string LauncherPath => Path.Combine(LauncherFolder, "revitlookup.exe");

    /// <summary>
    ///     Gets the number of the entries of the launcher folder in <c>PATH</c>.
    /// </summary>
    public int LauncherPathEntries
    {
        get
        {
            var target = mode is InstallationMode.SingleUser ? EnvironmentVariableTarget.User : EnvironmentVariableTarget.Machine;
            var entries = Environment.GetEnvironmentVariable("PATH", target)?.Split(';') ?? [];

            return entries.Count(entry => string.Equals(Path.TrimEndingDirectorySeparator(entry), LauncherFolder, StringComparison.OrdinalIgnoreCase));
        }
    }

    private string LauncherFolder => mode is InstallationMode.SingleUser
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "RevitLookup")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "RevitLookup");

    /// <summary>
    ///     Gets the path of an installed file in the add-ins folder of a version of Revit.
    /// </summary>
    public string GetAddinPath(int revitVersion, params ReadOnlySpan<string> path)
    {
        var root = (mode, revitVersion) switch
        {
            (InstallationMode.SingleUser, _) => Environment.SpecialFolder.ApplicationData,
            (_, >= 2027) => Environment.SpecialFolder.ProgramFiles,
            _ => Environment.SpecialFolder.CommonApplicationData
        };

        return Path.Combine([Environment.GetFolderPath(root), "Autodesk", "Revit", "Addins", revitVersion.ToString(), .. path]);
    }

    /// <summary>
    ///     Installs a package and verifies the exit code of Windows Installer.
    /// </summary>
    /// <param name="package">The path to the package.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="replacedPackage">The path to the installed package that the new one replaces.</param>
    /// <param name="features">The identifiers of the features, or <see langword="null" /> to install the default features.</param>
    /// <param name="exitCode">The expected exit code.</param>
    public async Task InstallAsync(string package, CancellationToken cancellationToken, string? replacedPackage = null, string? features = null, int exitCode = 0)
    {
        await RunAsync(["/i", package, .. features is null ? Array.Empty<string>() : [$"ADDLOCAL={features}"]], exitCode, cancellationToken);
        if (exitCode != 0)
        {
            return;
        }

        _packages.Add(package);
        if (replacedPackage is not null)
        {
            _packages.Remove(replacedPackage);
        }
    }

    /// <summary>
    ///     Uninstalls a package and verifies the exit code of Windows Installer.
    /// </summary>
    /// <param name="package">The path to the package.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    public async Task UninstallAsync(string package, CancellationToken cancellationToken)
    {
        _packages.Remove(package);
        await RunAsync(["/x", package], expectedExitCode: 0, cancellationToken);
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        foreach (var package in _packages.ToArray())
        {
            await UninstallAsync(package, CancellationToken.None);
        }
    }

    /// <summary>
    ///     Runs Windows Installer without a user interface.
    /// </summary>
    /// <exception cref="InvalidOperationException">Windows Installer returned another exit code. The message contains the installation log.</exception>
    private static async Task RunAsync(string[] arguments, int expectedExitCode, CancellationToken cancellationToken)
    {
        var logPath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.log");
        using var process = Process.Start(Path.Combine(Environment.SystemDirectory, "msiexec.exe"), [.. arguments, "/quiet", "/norestart", "/L*v", logPath]);
        await process.WaitForExitAsync(cancellationToken);

        if (process.ExitCode != expectedExitCode)
        {
            throw new InvalidOperationException($"Windows Installer returned {process.ExitCode} for '{string.Join(' ', arguments)}'. The test expects {expectedExitCode}. {await File.ReadAllTextAsync(logPath, cancellationToken)}");
        }

        File.Delete(logPath);
    }
}
