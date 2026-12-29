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

using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using RevitLookup.Launcher.Versions;

namespace RevitLookup.Launcher.Programs;

/// <summary>
///     Starts the programs of the installed versions as child processes.
/// </summary>
internal sealed class ProgramRunner : IProgramRunner
{
    /// <summary>
    ///     The environment variable that limits the command line to one version of Revit.
    /// </summary>
    public const string VersionVariable = "REVITLOOKUP_REVIT";

    /// <inheritdoc />
    /// <remarks>The program ends together with the launcher. The launcher ignores Ctrl+C, because the console sends it to the program too.</remarks>
    public int Run(InstalledVersion version, IReadOnlyList<string> arguments)
    {
        using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, static context => context.Cancel = true);
        using var quit = PosixSignalRegistration.Create(PosixSignal.SIGQUIT, static context => context.Cancel = true);

        var startInfo = CreateStartInfo(version, arguments);
        if (OperatingSystem.IsLinux())
        {
            startInfo.KillOnParentExit = true;
        }

        using var process = Start(version, startInfo);
        using var job = OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600) ? ChildProcessJob.Create(process) : null;
        process.WaitForExit();

        return process.ExitCode;
    }

    /// <inheritdoc />
    /// <remarks>The program has no window and no console, therefore it doesn't change the encoding of the console of the launcher.</remarks>
    public async Task<string> ReadAsync(InstalledVersion version, IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        using var input = File.OpenNullHandle();

        var startInfo = CreateStartInfo(version, arguments);
        startInfo.CreateNoWindow = true;
        startInfo.StandardInputHandle = input;
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;
        startInfo.StandardOutputEncoding = Encoding.UTF8;
        if (OperatingSystem.IsLinux() || OperatingSystem.IsWindows())
        {
            startInfo.KillOnParentExit = true;
        }

        try
        {
            var result = await Process.RunAndCaptureTextAsync(startInfo, cancellationToken);

            return result.StandardOutput;
        }
        catch (Win32Exception exception)
        {
            throw CreateException(version, exception);
        }
    }

    private static ProcessStartInfo CreateStartInfo(InstalledVersion version, IReadOnlyList<string> arguments)
    {
        if (!Path.IsPathFullyQualified(version.ProgramPath))
        {
            throw ProgramException.CreateDamaged(version, $"has no full path ('{version.ProgramPath}')");
        }

        var startInfo = new ProcessStartInfo(version.ProgramPath, arguments);
        if (arguments is not ["mcp"])
        {
            // The MCP server finds the open Revit of each version
            startInfo.Environment[VersionVariable] = version.Name;
        }

        return startInfo;
    }

    private static Process Start(InstalledVersion version, ProcessStartInfo startInfo)
    {
        try
        {
            return Process.Start(startInfo)!;
        }
        catch (Win32Exception exception)
        {
            throw CreateException(version, exception);
        }
    }

    private static ProgramException CreateException(InstalledVersion version, Win32Exception exception)
    {
        // The message of the exception contains the current directory, which has no relation to the problem
        return ProgramException.CreateDamaged(version, $"failed to start: {new Win32Exception(exception.NativeErrorCode).Message.TrimEnd('.')} ('{version.ProgramPath}')");
    }
}
