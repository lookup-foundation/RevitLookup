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

namespace RevitLookup.ServiceDefaults;

/// <summary>
///     Replaces a file through a temporary one in the same folder and observes its changes.
/// </summary>
/// <remarks>Another process reads either the previous content or the complete new one.</remarks>
public static class AtomicFile
{
    /// <summary>
    ///     Replaces a file or creates it.
    /// </summary>
    /// <param name="path">The path of the file in an existing folder.</param>
    /// <param name="writeTemporaryFile">The action that writes the complete content to the path of the temporary file.</param>
    /// <remarks>If the action or the replacement fails, the file has its previous content.</remarks>
    public static void Replace(string path, Action<string> writeTemporaryFile)
    {
        var temporaryPath = $"{path}.{Environment.ProcessId}.tmp";

        try
        {
            writeTemporaryFile(temporaryPath);
            File.Move(temporaryPath, path, overwrite: true);
        }
        finally
        {
            File.Delete(temporaryPath);
        }
    }

    /// <summary>
    ///     Observes the creation, the replacement, and the changes of a file by any process.
    /// </summary>
    /// <param name="path">The path of the file. The method creates its folder, because the operating system reports only the changes of an existing folder.</param>
    /// <param name="onChanged">The action after a change. It runs on a thread of the observer.</param>
    /// <returns>The observer, which the caller disposes.</returns>
    /// <exception cref="IOException">The operating system can't create the folder or observe it.</exception>
    /// <exception cref="UnauthorizedAccessException">The access to the folder is denied.</exception>
    public static FileSystemWatcher Watch(string path, Action onChanged)
    {
        var folder = Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        var watcher = new FileSystemWatcher(folder.FullName, Path.GetFileName(path));
        watcher.Created += (_, _) => onChanged();
        watcher.Changed += (_, _) => onChanged();
        watcher.Renamed += (_, _) => onChanged();
        watcher.EnableRaisingEvents = true;

        return watcher;
    }
}
