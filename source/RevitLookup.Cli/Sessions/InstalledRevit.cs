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

namespace RevitLookup.Cli.Sessions;

/// <summary>
///     Finds the version of Revit for which this program is installed.
/// </summary>
internal static class InstalledRevit
{
    /// <summary>
    ///     The environment variable that replaces the version of the installed add-in.
    /// </summary>
    public const string VersionVariable = "REVITLOOKUP_REVIT";

    /// <summary>
    ///     Finds the version of Revit.
    /// </summary>
    /// <returns>The year in the name of the version, or <see langword="null" /> if the variable is empty and the parent folder contains no add-in.</returns>
    /// <remarks>The add-in contains this program in the folder <c>Cli</c>. The major version of the add-in is the year of its Revit.</remarks>
    public static string? FindVersion()
    {
        if (Environment.GetEnvironmentVariable(VersionVariable) is { Length: > 0 } version)
        {
            return version;
        }

        var addin = new FileInfo(Path.Combine(AppContext.BaseDirectory, "..", "RevitLookup.dll"));

        return addin.Exists ? $"{FileVersionInfo.GetVersionInfo(addin.FullName).FileMajorPart}" : null;
    }
}
