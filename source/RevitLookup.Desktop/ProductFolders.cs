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

using RevitLookup.Contracts.Folders;

namespace RevitLookup.Desktop;

/// <summary>
///     Represents the folders with the files that the window process writes.
/// </summary>
internal sealed record ProductFolders
{
    /// <summary>
    ///     Gets or initializes the folder of the settings, which move with the user to another computer.
    /// </summary>
    public required string RoamingPath { get; init; }

    /// <summary>
    ///     Gets or initializes the folder of the logs, which belong to this computer.
    /// </summary>
    public required string LocalPath { get; init; }

    /// <summary>
    ///     Gets the folder with the log files.
    /// </summary>
    public string LogPath => Path.Combine(LocalPath, "Logs");

    /// <summary>
    ///     Gets or initializes the folder with the settings of RevitLookup with WPF windows, which the window process only reads.
    /// </summary>
    public required string WpfPath { get; init; }

    /// <summary>
    ///     Creates the folders from the options of the product.
    /// </summary>
    /// <param name="options">The options with the name of the folder.</param>
    /// <returns>The <see cref="ProductFolders" />.</returns>
    public static ProductFolders Create(ProductFolderOptions options)
    {
        return new ProductFolders
        {
            RoamingPath = options.RoamingDataPath,
            LocalPath = options.LocalDataPath,
            WpfPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), options.Name)
        };
    }

    /// <summary>
    ///     Gets the path of the settings of one version of Revit.
    /// </summary>
    /// <param name="rootPath"><see cref="RoamingPath" /> or <see cref="WpfPath" />.</param>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <returns>The path of the folder.</returns>
    public static string GetSettingsPath(string rootPath, string revitVersion)
    {
        return Path.Combine(rootPath, revitVersion, "Settings");
    }
}
