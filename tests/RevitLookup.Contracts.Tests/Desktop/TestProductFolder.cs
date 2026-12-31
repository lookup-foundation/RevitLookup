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

internal sealed class TestProductFolder
{
    private readonly ProductFolderOptions _options = new() { Name = $"RevitLookup.Tests.{Guid.NewGuid():N}" };

    public string Name => _options.Name;

    public string LogPath => Path.Combine(_options.LocalDataPath, "Logs");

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
