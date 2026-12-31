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

using Microsoft.Extensions.Options;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Desktop.Settings.CommandLine;

/// <summary>
///     Represents the folders in which the installers of all versions put the launcher <c>revitlookup</c>.
/// </summary>
/// <param name="paths">The folders in the order of the search.</param>
internal sealed class LauncherFolders(IReadOnlyList<string> paths)
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="LauncherFolders" /> class with the folders of an installation for the current user and of an installation for all users.
    /// </summary>
    /// <param name="productFolder">The options with the name of the product folder.</param>
    /// <remarks>
    ///     The folder of the user is the first one, because the launcher also prefers the versions of the user.
    ///     A development build has another product folder and doesn't find the launcher of a release.
    /// </remarks>
    public LauncherFolders(IOptions<ProductFolderOptions> productFolder) : this(GetInstallationPaths(productFolder.Value))
    {
    }

    /// <summary>
    ///     Gets the folders in the order of the search. An operating system without an installer has no folders.
    /// </summary>
    public IReadOnlyList<string> Paths { get; } = paths;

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

    private static string[] GetInstallationPaths(ProductFolderOptions options)
    {
        if (!OperatingSystem.IsWindows())
        {
            return [];
        }

        var productPath = Path.Combine(ProductFolderOptions.CompanyFolderName, options.Name);

        return
        [
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", productPath),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), productPath)
        ];
    }
}
