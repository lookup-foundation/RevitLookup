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
using Microsoft.Extensions.Logging;

namespace RevitLookup.Desktop.Settings.CommandLine;

/// <summary>
///     Opens the terminal of the current user.
/// </summary>
/// <param name="folders">The folders in which the terminal finds programs.</param>
/// <param name="start">The function that starts a program.</param>
/// <param name="logger">The logger of the failures.</param>
internal sealed partial class Terminal(TerminalFolders folders, Action<ProcessStartInfo> start, ILogger<Terminal> logger)
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="Terminal" /> class that starts the programs of the computer.
    /// </summary>
    /// <param name="folders">The folders in which the terminal finds programs.</param>
    /// <param name="logger">The logger of the failures.</param>
    public Terminal(TerminalFolders folders, ILogger<Terminal> logger) : this(folders, static program => Process.Start(program)?.Dispose(), logger)
    {
    }

    /// <summary>
    ///     Opens Windows Terminal, or Windows PowerShell on a computer without it.
    /// </summary>
    /// <exception cref="Win32Exception">Windows rejects the start of both programs.</exception>
    public void Open()
    {
        try
        {
            Start("wt.exe");
        }
        catch (Win32Exception exception)
        {
            LogWindowsTerminalFailed(logger, exception);
            Start("powershell.exe");
        }
    }

    private void Start(string programName)
    {
        start(new ProcessStartInfo(programName)
        {
            Environment = { [TerminalFolders.VariableName] = folders.PathVariable },
            WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
        });
    }

    [LoggerMessage(LogLevel.Information, "Windows Terminal could not start, and Windows PowerShell replaces it")]
    private static partial void LogWindowsTerminalFailed(ILogger logger, Exception exception);
}
