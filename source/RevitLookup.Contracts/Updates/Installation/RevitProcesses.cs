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
using System.Globalization;

namespace RevitLookup.Contracts.Updates.Installation;

/// <summary>
///     Represents the open Revit processes of one version.
/// </summary>
/// <param name="revitVersion">The year in the name of the Revit version.</param>
/// <param name="getConnectedProcessIds">The function that returns the identifiers of the processes with a connected add-in.</param>
internal sealed class RevitProcesses(string revitVersion, Func<IEnumerable<int>> getConnectedProcessIds) : IRevitProcesses
{
    private const string ProcessName = "Revit";

    // The file version of Revit 2027 is 27.0
    private readonly int? _majorVersion = int.TryParse(revitVersion, NumberStyles.None, CultureInfo.InvariantCulture, out var year) ? year % 100 : null;

    /// <inheritdoc />
    /// <remarks>If another Revit starts during the wait, the method also waits for its end.</remarks>
    public async Task WaitForExitAsync(CancellationToken cancellationToken)
    {
        while (FindAll() is { Count: > 0 } processes)
        {
            try
            {
                await Task.WhenAll(processes.Select(process => process.WaitForExitAsync(cancellationToken))).ConfigureAwait(false);
            }
            finally
            {
                processes.ForEach(static process => process.Dispose());
            }
        }
    }

    /// <summary>
    ///     Determines whether a Revit is open.
    /// </summary>
    /// <returns><see langword="true" /> if a process exists; otherwise, <see langword="false" />.</returns>
    public bool IsAnyOpen()
    {
        var processes = FindAll();
        processes.ForEach(static process => process.Dispose());

        return processes.Count > 0;
    }

    private List<Process> FindAll()
    {
        var processes = new Dictionary<int, Process>();

        foreach (var processId in getConnectedProcessIds())
        {
            if (FindRunning(processId) is { } process)
            {
                processes.TryAdd(processId, process);
            }
        }

        foreach (var process in Process.GetProcessesByName(ProcessName))
        {
            if (!HasVersion(process) || !processes.TryAdd(process.Id, process))
            {
                process.Dispose();
            }
        }

        return [..processes.Values];
    }

    private static Process? FindRunning(int processId)
    {
        try
        {
            return Process.GetProcessById(processId);
        }
        catch (ArgumentException)
        {
            // The process ended before its add-in closed the connection
            return null;
        }
    }

    private bool HasVersion(Process process)
    {
        try
        {
            return process.MainModule?.FileVersionInfo.FileMajorPart == _majorVersion;
        }
        catch (Exception exception) when (exception is Win32Exception or InvalidOperationException)
        {
            // The process of another user is inaccessible, and a closed process has no module
            return false;
        }
    }
}
