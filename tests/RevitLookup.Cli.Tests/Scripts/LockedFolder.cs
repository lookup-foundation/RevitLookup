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

namespace RevitLookup.Cli.Tests.Scripts;

/// <summary>
///     Represents a folder that the operating system doesn't delete.
/// </summary>
/// <remarks>Windows preserves a folder with an open file. Linux preserves the files of a folder without the permission to write.</remarks>
internal sealed class LockedFolder : IDisposable
{
    private readonly FileStream? _openFile;
    private readonly string _path;

    /// <summary>
    ///     Initializes a new instance of the <see cref="LockedFolder" /> class.
    /// </summary>
    /// <param name="filePath">The path of a file in the folder.</param>
    public LockedFolder(string filePath)
    {
        _path = Path.GetDirectoryName(filePath)!;

        if (OperatingSystem.IsWindows())
        {
            _openFile = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.None);
        }
        else
        {
            File.SetUnixFileMode(_path, UnixFileMode.UserRead | UnixFileMode.UserExecute);
        }
    }

    /// <summary>
    ///     Gets a value indicating whether the folder exists.
    /// </summary>
    public bool Exists => Directory.Exists(_path);

    /// <inheritdoc />
    /// <remarks>The method deletes the folder.</remarks>
    public void Dispose()
    {
        if (OperatingSystem.IsWindows())
        {
            _openFile!.Dispose();
        }
        else
        {
            File.SetUnixFileMode(_path, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        Directory.Delete(_path, recursive: true);
    }
}
