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

namespace RevitLookup.Playground.Revit.Model.Session;

/// <summary>
///     Calculates the values of the application from the version of Revit.
/// </summary>
internal static class ApplicationValues
{
    /// <summary>
    ///     Creates the number of the build.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <returns>The date of the build and the architecture.</returns>
    public static string CreateBuild(int revitVersion)
    {
        var date = new DateTime(revitVersion - 1, 2, 1).AddDays(SampleRandom.Create($"Application/{revitVersion}/VersionBuild").Int(0, 45));

        return string.Create(CultureInfo.InvariantCulture, $"{date:yyyyMMdd}_1515(x64)");
    }

    /// <summary>
    ///     Returns the folders with the families.
    /// </summary>
    /// <param name="revitVersion">The year in the name of the version.</param>
    /// <returns>The folders by the names of the libraries.</returns>
    public static IDictionary<string, string> GetLibraryPaths(int revitVersion)
    {
        return new Dictionary<string, string>
        {
            ["Imperial Library"] = $@"C:\ProgramData\Autodesk\RVT {revitVersion}\Libraries\English-Imperial",
            ["Metric Library"] = $@"C:\ProgramData\Autodesk\RVT {revitVersion}\Libraries\English"
        };
    }
}
