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
using System.Runtime.InteropServices;
using System.Text;
using RevitLookup.Cli.Sessions;
using Sourcy.DotNet;

namespace RevitLookup.Cli.Tests;

/// <summary>
///     Represents the executable of the command line.
/// </summary>
internal static class CliExecutable
{
    /// <summary>
    ///     Gets the path of the executable in the configuration of the tests.
    /// </summary>
    public static string Path { get; } = Find();

    /// <summary>
    ///     Runs a command as a separate process.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <param name="arguments">The arguments of the command line.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="searchPath">The folders in which the process searches for programs, or <see langword="null" /> for the ones of the test.</param>
    /// <returns>
    ///     A task that represents the asynchronous command.
    ///     The task result contains the exit code and the output.
    /// </returns>
    public static async Task<CommandResult> RunAsync(string revitVersion, string[] arguments, CancellationToken cancellationToken, string? searchPath = null)
    {
        var startInfo = new ProcessStartInfo(Path, arguments)
        {
            Environment = { [InstalledRevit.VersionVariable] = revitVersion },
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        if (searchPath is not null)
        {
            // Without PATH, the executable finds the runtime through this variable
            startInfo.Environment["DOTNET_ROOT"] = System.IO.Path.GetFullPath(System.IO.Path.Combine(RuntimeEnvironment.GetRuntimeDirectory(), "..", "..", ".."));
            startInfo.Environment["PATH"] = searchPath;
        }

        using var process = Process.Start(startInfo)!;
        var output = process.StandardOutput.ReadToEndAsync(cancellationToken);
        var error = process.StandardError.ReadToEndAsync(cancellationToken);
        await process.WaitForExitAsync(cancellationToken);

        return new CommandResult(process.ExitCode, await output, await error);
    }

    private static string Find()
    {
        var configuration = typeof(CliExecutable).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()!.Configuration;
        var fileName = OperatingSystem.IsWindows() ? "RevitLookup.Cli.exe" : "RevitLookup.Cli";

        return System.IO.Path.Combine(Projects.RevitLookup_Cli.DirectoryName!, "bin", configuration, "net11.0", fileName);
    }
}
