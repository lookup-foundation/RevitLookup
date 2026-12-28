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
using RevitLookup.Contracts.Folders;

namespace RevitLookup.Contracts.Tests.Desktop;

/// <summary>
///     Represents the folder of the settings and the logs for the window processes of one test.
/// </summary>
internal sealed class TestProductFolder
{
    private readonly ProductFolderOptions _options = new() { Name = $"RevitLookup.Tests.{Guid.NewGuid():N}" };

    /// <summary>
    ///     Gets the name of the folder.
    /// </summary>
    public string Name => _options.Name;

    /// <summary>
    ///     Finds the process that writes to the folder.
    /// </summary>
    /// <param name="processId">The identifier of the last started process, or <see langword="null" /> if the test started no process.</param>
    /// <returns>The process, or <see langword="null" /> if no process is running.</returns>
    public static Process? FindProcess(int? processId)
    {
        try
        {
            return processId is null ? null : Process.GetProcessById(processId.Value);
        }
        catch (ArgumentException)
        {
            // The process already ended
            return null;
        }
    }

    /// <summary>
    ///     Waits for the end of the process and deletes the folder.
    /// </summary>
    /// <param name="process">The process whose connection is closed, or <see langword="null" /> if no process is running.</param>
    public async Task DeleteAsync(Process? process)
    {
        if (process is not null)
        {
            await process.WaitForExitAsync();
        }

        string[] paths = [_options.RoamingDataPath, _options.LocalDataPath];
        foreach (var path in paths.Where(Directory.Exists))
        {
            Directory.Delete(path, recursive: true);
        }
    }
}
