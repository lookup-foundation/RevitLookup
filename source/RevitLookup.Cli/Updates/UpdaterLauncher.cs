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
using RevitLookup.Contracts.Updates.Installation;

namespace RevitLookup.Cli.Updates;

/// <summary>
///     Starts a copy of the updater outside the folders that Windows Installer replaces.
/// </summary>
/// <param name="revitVersion">The year in the name of the Revit version.</param>
/// <param name="kind">The kind of the installation.</param>
/// <param name="installedFolder">The folder of the installed updater.</param>
/// <param name="copyFolder">The folder of the copy.</param>
/// <param name="startProcess">The function that starts a process.</param>
internal sealed class UpdaterLauncher(string revitVersion, InstallationKind kind, string installedFolder, string copyFolder, Func<ProcessStartInfo, Process?> startProcess) : IUpdater
{
    /// <summary>
    ///     The code <c>ERROR_CANCELLED</c>, which Windows returns if a person selects <b>No</b> in the question about the administrator rights.
    /// </summary>
    private const int CanceledErrorCode = 1223;

    /// <inheritdoc />
    public void Start(string packagePath, string sha256)
    {
        Directory.CreateDirectory(copyFolder);
        foreach (var file in new DirectoryInfo(installedFolder).EnumerateFiles())
        {
            file.CopyTo(Path.Combine(copyFolder, file.Name), overwrite: true);
        }

        var commandLine = new UpdaterCommandLine(Environment.ProcessId, revitVersion, packagePath, sha256);

        // The shell starts the updater without the open files of this process. The rights of an administrator require the shell
        var startInfo = new ProcessStartInfo(Path.Combine(copyFolder, UpdaterCommandLine.ExecutableName), commandLine.ToArguments())
        {
            UseShellExecute = true,
            Verb = kind is InstallationKind.MultiUser ? "runas" : string.Empty,
            WorkingDirectory = copyFolder
        };

        try
        {
            startProcess(startInfo)?.Dispose();
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == CanceledErrorCode)
        {
            throw new OperationCanceledException("The administrator rights are declined.", exception);
        }
    }
}
