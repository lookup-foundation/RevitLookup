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

using System.Text;
using RevitLookup.Contracts.Sessions;

namespace RevitLookup.Playground.Revit.Model.Sessions;

/// <summary>
///     Represents the folders of the emulated Revit with its settings and journals.
/// </summary>
/// <param name="revitVersion">The year in the name of the version.</param>
/// <remarks>The first request creates the folders in the temporary folder of the user. A client changes the files as it changes the files of Revit.</remarks>
internal sealed class RevitFolders(int revitVersion) : IDisposable
{
    private readonly Lock _lock = new();
    private RevitConfiguration? _configuration;
    private DirectoryInfo? _root;

    /// <summary>
    ///     Finds the files with the settings and creates them at the first call.
    /// </summary>
    /// <returns>The paths.</returns>
    public RevitConfiguration GetConfiguration()
    {
        lock (_lock)
        {
            return _configuration ??= CreateFiles();
        }
    }

    /// <summary>
    ///     Deletes the folders.
    /// </summary>
    public void Dispose()
    {
        lock (_lock)
        {
            if (_root is null)
            {
                return;
            }

            // Windows can't delete a read-only file
            foreach (var file in _root.EnumerateFiles("*", SearchOption.AllDirectories))
            {
                file.Attributes = FileAttributes.Normal;
            }

            _root.Delete(recursive: true);
            _root = null;
            _configuration = null;
        }
    }

    private RevitConfiguration CreateFiles()
    {
        _root = Directory.CreateTempSubdirectory("RevitLookup.Playground.Revit.");

        var userFolder = _root.CreateSubdirectory(Path.Combine("Roaming", "Autodesk", "Revit", $"Autodesk Revit {revitVersion}"));
        var defaultFolder = _root.CreateSubdirectory(Path.Combine("ProgramData", "Autodesk", $"RVT {revitVersion}", "UserDataCache"));
        var journalFolder = _root.CreateSubdirectory(Path.Combine("Local", "Autodesk", "Revit", $"Autodesk Revit {revitVersion}", "Journals"));

        var configuration = new RevitConfiguration
        {
            Path = Path.Combine(userFolder.FullName, "Revit.ini"),
            DefaultPath = Path.Combine(defaultFolder.FullName, "Revit.ini"),
            JournalPath = Path.Combine(journalFolder.FullName, "journal.0042.txt")
        };

        var settings = RevitIni.Create(revitVersion, $@"C:\ProgramData\Autodesk\RVT {revitVersion}");
        File.WriteAllText(configuration.Path, RevitIni.FormatUserFile(settings), Encoding.Unicode);
        File.WriteAllText(configuration.DefaultPath, RevitIni.FormatDefaultFile(settings), Encoding.Unicode);
        File.WriteAllText(Path.Combine(journalFolder.FullName, "journal.0041.txt"), RevitIni.FormatJournal(settings));
        File.WriteAllText(configuration.JournalPath, "' 0:< Session started\r\n");

        return configuration;
    }
}
