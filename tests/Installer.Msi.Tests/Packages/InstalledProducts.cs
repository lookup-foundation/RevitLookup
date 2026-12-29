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
/// <remarks>Disposing the object ends the programs that it started and uninstalls the packages that the test didn't uninstall.</remarks>
internal sealed class InstalledProducts : IAsyncDisposable
{
    /// <summary>
    ///     The <see href="https://learn.microsoft.com/windows/win32/msi/error-codes">exit code</see> of a successful installation that requires a restart of Windows to delete a replaced file.
    /// </summary>
    public const int RestartRequired = 3010;

    private const int Success = 0;

    /// <summary>
    ///     The <see href="https://learn.microsoft.com/windows/win32/msi/error-codes">exit code</see> of an installation that stopped with an error and changed nothing.
    /// </summary>
    private const int InstallFailure = 1603;

    private readonly InstallationMode _mode;
    private readonly List<string> _packages = [];
    private readonly List<Process> _programs = [];

    private InstalledProducts(InstallationMode mode)
    {
        _mode = mode;
    }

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
            var target = _mode is InstallationMode.SingleUser ? EnvironmentVariableTarget.User : EnvironmentVariableTarget.Machine;
            var entries = Environment.GetEnvironmentVariable("PATH", target)?.Split(';') ?? [];

            return entries.Count(entry => string.Equals(Path.TrimEndingDirectorySeparator(entry), LauncherFolder, StringComparison.OrdinalIgnoreCase));
        }
    }

    /// <summary>
    ///     Gets the path to the folder of the company, which contains the folder of the launcher.
    /// </summary>
    public string CompanyFolder => _mode is InstallationMode.SingleUser
        ? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "LookupFoundation")
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "LookupFoundation");

    private string LauncherFolder => Path.Combine(CompanyFolder, "RevitLookup");

    /// <summary>
    ///     Creates an <see cref="InstalledProducts" /> for a computer without RevitLookup for Revit 2026 and Revit 2027.
    /// </summary>
    /// <param name="mode">The installation mode of the packages.</param>
    /// <exception cref="InvalidOperationException">The computer is not a runner of GitHub Actions.</exception>
    /// <remarks>The method deletes the folder of the company and the files that the compilation of the solution copied to the add-ins folders of the user.</remarks>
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

    /// <summary>
    ///     Gets the path of an installed file in the add-ins folder of a version of Revit.
    /// </summary>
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

    /// <summary>
    ///     Starts an installed program.
    /// </summary>
    /// <param name="path">The path to the program.</param>
    /// <returns>The running process. The object ends and disposes it.</returns>
    public Process StartProgram(string path)
    {
        var program = TestPrograms.Start(path);
        _programs.Add(program);

        return program;
    }

    /// <summary>
    ///     Installs a package and verifies the exit code of Windows Installer.
    /// </summary>
    /// <param name="package">The path to the package.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="replacedPackage">The path to the installed package that the new one replaces.</param>
    /// <param name="features">The identifiers of the features, or <see langword="null" /> to install the default features.</param>
    public async Task InstallAsync(string package, CancellationToken cancellationToken, string? replacedPackage = null, string? features = null)
    {
        await RunAsync(["/i", package, .. features is null ? Array.Empty<string>() : [$"ADDLOCAL={features}"]], [Success], cancellationToken);

        _packages.Add(package);
        if (replacedPackage is not null)
        {
            _packages.Remove(replacedPackage);
        }
    }

    /// <summary>
    ///     Installs a package while a process runs an executable that the package replaces.
    /// </summary>
    /// <param name="package">The path to the package.</param>
    /// <param name="replacedPackage">The path to the installed package that the new one replaces.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous installation.
    ///     The task result contains the exit code of Windows Installer: 0 or <see cref="RestartRequired" />.
    /// </returns>
    public async Task<int> InstallOverRunningProgramAsync(string package, string replacedPackage, CancellationToken cancellationToken)
    {
        var (exitCode, _) = await RunAsync(["/i", package], [Success, RestartRequired], cancellationToken);

        _packages.Add(package);
        _packages.Remove(replacedPackage);

        return exitCode;
    }

    /// <summary>
    ///     Starts the installation of a package and verifies that Windows Installer stops it with an error.
    /// </summary>
    /// <param name="package">The path to the package.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous installation.
    ///     The task result contains the installation log.
    /// </returns>
    public async Task<string> FailInstallationAsync(string package, CancellationToken cancellationToken)
    {
        var (_, log) = await RunAsync(["/i", package], [InstallFailure], cancellationToken);
        return log;
    }

    /// <summary>
    ///     Uninstalls a package and verifies the exit code of Windows Installer.
    /// </summary>
    /// <param name="package">The path to the package.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    public async Task UninstallAsync(string package, CancellationToken cancellationToken)
    {
        _packages.Remove(package);
        await RunAsync(["/x", package], [Success], cancellationToken);
    }

    /// <inheritdoc />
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

    /// <summary>
    ///     Runs Windows Installer without a user interface.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous operation of Windows Installer.
    ///     The task result contains the exit code and the installation log.
    /// </returns>
    /// <exception cref="InvalidOperationException">Windows Installer returned another exit code. The message contains the installation log.</exception>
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
