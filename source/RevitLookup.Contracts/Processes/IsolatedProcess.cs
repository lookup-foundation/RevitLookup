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
#if NET
using System.Runtime.Versioning;
#endif
using Windows.Win32;
using Windows.Win32.System.Threading;

namespace RevitLookup.Contracts.Processes;

/// <summary>
///     Starts a process that runs after the end of this process.
/// </summary>
/// <remarks>The started process inherits neither the open files nor the console of this process. Its current directory contains the executable.</remarks>
internal static class IsolatedProcess
{
    /// <summary>
    ///     Starts a process without a window.
    /// </summary>
    /// <param name="executablePath">The full path of the executable.</param>
    /// <param name="arguments">The arguments of the command line.</param>
    /// <returns>The identifier of the process.</returns>
    /// <exception cref="Win32Exception">The operating system rejected the start.</exception>
    public static int Start(string executablePath, string arguments)
    {
        if (OperatingSystem.IsWindowsVersionAtLeast(5, 1, 2600))
        {
            return StartWithoutInheritance(executablePath, arguments);
        }

        // The disposal closes the redirected streams. The terminal of this process receives no output
        using var process = Process.Start(new ProcessStartInfo(executablePath, arguments)
        {
            WorkingDirectory = Path.GetDirectoryName(executablePath),
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true
        })!;

        return process.Id;
    }

#if NET
    [SupportedOSPlatform("windows5.1.2600")]
#endif
    private static unsafe int StartWithoutInheritance(string executablePath, string arguments)
    {
        // CreateProcess writes to the command line
        var commandLine = $"\"{executablePath}\" {arguments}\0".ToCharArray();

        // The standard handles are empty, because a handle of this process is invalid in the other one
        var startupInfo = new STARTUPINFOW
        {
            cb = (uint)sizeof(STARTUPINFOW),
            dwFlags = STARTUPINFOW_FLAGS.STARTF_USESTDHANDLES
        };

        PROCESS_INFORMATION information;
        fixed (char* applicationName = executablePath)
        fixed (char* commandLinePointer = commandLine)
        fixed (char* currentDirectory = Path.GetDirectoryName(executablePath))
        {
            if (!PInvoke.CreateProcess(applicationName, commandLinePointer, lpProcessAttributes: null, lpThreadAttributes: null, bInheritHandles: false, PROCESS_CREATION_FLAGS.CREATE_NO_WINDOW, lpEnvironment: null, currentDirectory, &startupInfo, &information))
            {
                throw new Win32Exception(Marshal.GetLastWin32Error());
            }
        }

        PInvoke.CloseHandle(information.hThread);
        PInvoke.CloseHandle(information.hProcess);

        return (int)information.dwProcessId;
    }
}
