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
using Microsoft.VisualStudio.SolutionPersistence.Serializer;
using Sourcy.DotNet;

namespace RevitLookup.Playground.Addins;

/// <summary>
///     Represents an installed version of Revit that the solution supports.
/// </summary>
internal sealed record RevitInstallation
{
    private const string VendorFolderName = "Autodesk";
    private const string FolderPrefix = "Revit ";
    private const string ExecutableName = "Revit.exe";
    private const string ConfigurationPrefix = "Debug.R";

    /// <summary>
    ///     Gets or initializes the year in the name of the Revit version.
    /// </summary>
    /// <example><c>2027</c>.</example>
    public required int Version { get; init; }

    /// <summary>
    ///     Gets or initializes the configuration of the solution that compiles the add-in for the version.
    /// </summary>
    /// <example><c>Debug.R27</c>.</example>
    public required string Configuration { get; init; }

    /// <summary>
    ///     Finds the versions of Revit on this computer.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the versions in ascending order. The list is empty on a system other than Windows.
    /// </returns>
    public static async Task<IReadOnlyList<RevitInstallation>> FindAllAsync()
    {
        return OperatingSystem.IsWindows() ? await FindAllAsync(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)) : [];
    }

    /// <summary>
    ///     Finds the versions of Revit in a folder of programs.
    /// </summary>
    /// <param name="programsPath">The path of the folder that contains the folder of Autodesk.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the versions in ascending order. The list contains only the versions with <c>Revit.exe</c> in their folder and with a configuration in the solution.
    /// </returns>
    public static async Task<IReadOnlyList<RevitInstallation>> FindAllAsync(string programsPath)
    {
        var vendorPath = Path.Combine(programsPath, VendorFolderName);
        if (!Directory.Exists(vendorPath))
        {
            return [];
        }

        var solution = await SolutionSerializers.SlnXml.OpenAsync(Solutions.RevitLookup.FullName, CancellationToken.None);
        var configurations = solution.BuildTypes.ToHashSet();

        List<RevitInstallation> installations = [];
        foreach (var path in Directory.EnumerateDirectories(vendorPath, $"{FolderPrefix}*"))
        {
            if (!int.TryParse(Path.GetFileName(path.AsSpan())[FolderPrefix.Length..], NumberStyles.None, CultureInfo.InvariantCulture, out var version))
            {
                continue;
            }

            var configuration = $"{ConfigurationPrefix}{version % 100}";
            if (configurations.Contains(configuration) && File.Exists(Path.Combine(path, ExecutableName)))
            {
                installations.Add(new RevitInstallation { Version = version, Configuration = configuration });
            }
        }

        return [.. installations.OrderBy(static installation => installation.Version)];
    }
}
