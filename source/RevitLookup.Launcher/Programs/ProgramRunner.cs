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
using RevitLookup.Launcher.Versions;

namespace RevitLookup.Launcher.Programs;

/// <summary>
///     Starts the program of an installed version as a child process.
/// </summary>
internal static class ProgramRunner
{
    /// <summary>
    ///     Runs a command with the standard streams of the launcher.
    /// </summary>
    /// <param name="version">The version that runs the command.</param>
    /// <param name="arguments">The arguments of the command line.</param>
    /// <returns>The exit code of the program.</returns>
    /// <exception cref="ProgramException">The program failed to start.</exception>
    /// <remarks>The program ends together with the launcher. The launcher ignores Ctrl+C, because the console sends it to the program too.</remarks>
    public static int Run(InstalledVersion version, IEnumerable<string> arguments)
    {
        using var interrupt = PosixSignalRegistration.Create(PosixSignal.SIGINT, static context => context.Cancel = true);
        using var quit = PosixSignalRegistration.Create(PosixSignal.SIGQUIT, static context => context.Cancel = true);

        using var process = Start(version, arguments);
        using var job = OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600) ? ChildProcessJob.Create(process) : null;
        process.WaitForExit();

        return process.ExitCode;
    }

    private static Process Start(InstalledVersion version, IEnumerable<string> arguments)
    {
        if (!Path.IsPathFullyQualified(version.ProgramPath))
        {
            throw new ProgramException(version, $"has no full path ('{version.ProgramPath}')");
        }

        var startInfo = new ProcessStartInfo(version.ProgramPath, arguments);
        if (OperatingSystem.IsLinux())
        {
            startInfo.KillOnParentExit = true;
        }

        try
        {
            return Process.Start(startInfo)!;
        }
        catch (Win32Exception exception)
        {
            // The message of the exception contains the current directory, which has no relation to the problem
            throw new ProgramException(version, $"failed to start: {new Win32Exception(exception.NativeErrorCode).Message.TrimEnd('.')} ('{version.ProgramPath}')");
        }
    }
}
