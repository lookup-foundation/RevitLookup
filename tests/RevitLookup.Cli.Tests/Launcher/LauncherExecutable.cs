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
using System.Reflection;
using System.Text;
using RevitLookup.Launcher.Versions;
using Sourcy.DotNet;

namespace RevitLookup.Cli.Tests.Launcher;

/// <summary>
///     Represents the executable of the launcher.
/// </summary>
internal static class LauncherExecutable
{
    /// <summary>
    ///     Gets the path of the executable in the configuration of the tests.
    /// </summary>
    public static string FilePath { get; } = Find();

    /// <summary>
    ///     Runs a command as a separate process.
    /// </summary>
    /// <param name="programPaths">The registered programs, the one of the latest version first.</param>
    /// <param name="arguments">The arguments of the command line.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous command.
    ///     The task result contains the exit code and the output.
    /// </returns>
    public static async Task<CommandResult> RunAsync(string[] programPaths, string[] arguments, CancellationToken cancellationToken)
    {
        var startInfo = CreateStartInfo(programPaths, arguments);
        startInfo.StandardOutputEncoding = Encoding.UTF8;
        startInfo.StandardErrorEncoding = Encoding.UTF8;
        var result = await Process.RunAndCaptureTextAsync(startInfo, cancellationToken);

        return new CommandResult(result.ExitStatus.ExitCode, result.StandardOutput, result.StandardError);
    }

    /// <summary>
    ///     Describes a process with redirected streams.
    /// </summary>
    /// <param name="programPaths">The registered programs, the one of Revit 2027 first, then the one of Revit 2026.</param>
    /// <param name="arguments">The arguments of the command line.</param>
    /// <returns>The description of the process.</returns>
    public static ProcessStartInfo CreateStartInfo(string[] programPaths, string[] arguments)
    {
        return new ProcessStartInfo(FilePath, arguments)
        {
            Environment = { [InstalledVersions.Variable] = string.Concat(programPaths.Select(static (path, index) => $"{2027 - index}={path}{Path.PathSeparator}").DefaultIfEmpty($"{Path.PathSeparator}")) },
            RedirectStandardOutput = true,
            RedirectStandardError = true
        };
    }

    private static string Find()
    {
        var configuration = typeof(LauncherExecutable).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
        var fileName = OperatingSystem.IsWindows() ? "revitlookup.exe" : "revitlookup";

        return Path.Combine(Projects.RevitLookup_Launcher.DirectoryName!, "bin", configuration, "net11.0", fileName);
    }
}
