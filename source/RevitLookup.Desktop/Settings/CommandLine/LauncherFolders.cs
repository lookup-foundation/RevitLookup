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

using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Desktop.Settings.CommandLine;

/// <summary>
///     Represents the folders in which the installers of all versions put the launcher <c>revitlookup</c>.
/// </summary>
/// <param name="paths">The folders in the order of the search.</param>
internal sealed class LauncherFolders(IReadOnlyList<string> paths)
{
    /// <summary>
    ///     Gets the folders in the order of the search.
    /// </summary>
    public IReadOnlyList<string> Paths { get; } = paths;

    /// <summary>
    ///     Creates the folders of an installation for the current user and of an installation for all users.
    /// </summary>
    /// <param name="options">The options with the name of the product folder.</param>
    /// <returns>The folders, or an empty list on an operating system without an installer.</returns>
    /// <remarks>
    ///     The folder of the user is the first one, because the launcher also prefers the versions of the user.
    ///     A development build has another product folder and doesn't find the launcher of a release.
    /// </remarks>
    public static LauncherFolders Create(ProductFolderOptions options)
    {
        if (!OperatingSystem.IsWindows())
        {
            return new LauncherFolders([]);
        }

        var productPath = Path.Combine(ProductFolderOptions.CompanyFolderName, options.Name);

        return new LauncherFolders(
        [
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", productPath),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), productPath)
        ]);
    }

    /// <summary>
    ///     Finds the installed launcher.
    /// </summary>
    /// <returns>The full path of the launcher, or <see langword="null" /> if no folder contains it.</returns>
    public string? FindLauncher()
    {
        return Paths
            .Select(static path => Path.Combine(path, TerminalFolders.GetFileName(TerminalFolders.ProgramName)))
            .FirstOrDefault(File.Exists);
    }
}
