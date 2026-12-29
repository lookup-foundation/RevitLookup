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

using System.Globalization;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Updates.Releases;

namespace RevitLookup.Contracts.Updates.Installation;

/// <summary>
///     Represents the installed RevitLookup.
/// </summary>
/// <param name="Version">The version, whose major part is the year of Revit.</param>
/// <param name="Kind">The kind of the installation.</param>
internal sealed record InstalledProduct(ReleaseVersion Version, InstallationKind Kind)
{
    private const string BundleExtension = ".bundle";

    private static readonly string AddinsFolder = Path.Combine("Autodesk", "Revit", "Addins");

    /// <summary>
    ///     Finds the installation that contains a program.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <param name="folder">The folder of the program.</param>
    /// <returns>The installation, or <see langword="null" /> if the folder is outside the folders of the Revit add-ins.</returns>
    /// <remarks>A build without the version of a release counts as the earliest version for its Revit.</remarks>
    public static InstalledProduct? Find(string revitVersion, string folder)
    {
        if (FindKind(folder, revitVersion) is not { } kind || !int.TryParse(revitVersion, NumberStyles.None, CultureInfo.InvariantCulture, out var year))
        {
            return null;
        }

        var version = ReleaseVersion.TryParse(ProductVersion.Current, out var current) && current.Major == year ? current : new ReleaseVersion(year, Minor: 0, Patch: 0, IsPreview: true);

        return new InstalledProduct(version, kind);
    }

    /// <summary>
    ///     Finds the kind of an installation by its folder.
    /// </summary>
    /// <param name="folder">The folder of a program of the installation.</param>
    /// <param name="revitVersion">The year in the name of the Revit version.</param>
    /// <returns>The kind, or <see langword="null" /> for the output of a build.</returns>
    /// <remarks>WinGet starts one of the two installers, therefore its installation has the same folders.</remarks>
    public static InstallationKind? FindKind(string folder, string revitVersion)
    {
        var path = Path.GetFullPath(folder);

        if (IsAddin(Environment.SpecialFolder.ApplicationData))
        {
            return InstallationKind.SingleUser;
        }

        if (IsAddin(Environment.SpecialFolder.CommonApplicationData) || IsAddin(Environment.SpecialFolder.ProgramFiles))
        {
            return InstallationKind.MultiUser;
        }

        return path.Split(Path.DirectorySeparatorChar).Any(static name => name.EndsWith(BundleExtension, StringComparison.OrdinalIgnoreCase)) ? InstallationKind.Bundle : null;

        bool IsAddin(Environment.SpecialFolder root)
        {
            var addins = Path.Combine(Environment.GetFolderPath(root), AddinsFolder, revitVersion) + Path.DirectorySeparatorChar;

            return path.StartsWith(addins, StringComparison.OrdinalIgnoreCase);
        }
    }
}
