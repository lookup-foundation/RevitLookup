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

namespace RevitLookup.Desktop.Tests.Settings.Transfer;

/// <summary>
///     Represents a temporary folder with the settings of RevitLookup with WPF windows.
/// </summary>
internal sealed class WpfFolder : IDisposable
{
    private static readonly string[] FileNames = ["Application.json", "LookupEngine.json", "Visualization.json"];

    private readonly string _path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "RevitLookup.Desktop.Tests", Guid.NewGuid().ToString("N"));

    /// <summary>
    ///     Gets the folders of the window process with this folder as the source.
    /// </summary>
    public ProductFolders Folders => new()
    {
        RoamingPath = System.IO.Path.Combine(_path, "Roaming"),
        LocalPath = System.IO.Path.Combine(_path, "Local"),
        WpfPath = Path
    };

    /// <summary>
    ///     Gets the path of the folder.
    /// </summary>
    public string Path => System.IO.Path.Combine(_path, "Wpf");

    /// <summary>
    ///     Finds the path of a file.
    /// </summary>
    /// <param name="revitVersion">The version of Revit.</param>
    /// <param name="fileName">The name of the file.</param>
    /// <returns>The path.</returns>
    public string GetPath(int revitVersion, string fileName)
    {
        return System.IO.Path.Combine(Path, $"{revitVersion}", "Settings", fileName);
    }

    /// <summary>
    ///     Copies the files that RevitLookup with WPF windows wrote.
    /// </summary>
    /// <param name="sampleVersion">The version of Revit of the sample: 2023, 2026, or 2027 with the defaults.</param>
    /// <param name="revitVersion">The version of Revit in the folder, or <see langword="null" /> for the one of the sample.</param>
    public void AddSample(int sampleVersion, int? revitVersion = null)
    {
        foreach (var fileName in FileNames)
        {
            Write(revitVersion ?? sampleVersion, fileName, ReadSample(sampleVersion, fileName));
        }
    }

    /// <summary>
    ///     Reads a file that RevitLookup with WPF windows wrote.
    /// </summary>
    /// <param name="sampleVersion">The version of Revit.</param>
    /// <param name="fileName">The name of the file.</param>
    /// <returns>The text.</returns>
    public static string ReadSample(int sampleVersion, string fileName)
    {
        return File.ReadAllText(System.IO.Path.Combine(AppContext.BaseDirectory, "Settings", "Transfer", "WpfSettings", $"{sampleVersion}", fileName));
    }

    /// <summary>
    ///     Writes a file.
    /// </summary>
    /// <param name="revitVersion">The version of Revit.</param>
    /// <param name="fileName">The name of the file.</param>
    /// <param name="text">The content.</param>
    /// <returns>The path of the file.</returns>
    public string Write(int revitVersion, string fileName, string text)
    {
        var path = GetPath(revitVersion, fileName);
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        File.WriteAllText(path, text);

        return path;
    }

    /// <summary>
    ///     Reads the content and the time of each file.
    /// </summary>
    /// <returns>The files in the order of their paths.</returns>
    public IReadOnlyList<(string Path, string Text, DateTime LastWriteTime)> ReadFiles()
    {
        return Directory.EnumerateFileSystemEntries(Path, "*", SearchOption.AllDirectories)
            .Order(StringComparer.Ordinal)
            .Select(static path => (path, File.Exists(path) ? File.ReadAllText(path) : "", File.GetLastWriteTimeUtc(path)))
            .ToArray();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (Directory.Exists(_path))
        {
            Directory.Delete(_path, recursive: true);
        }
    }
}
