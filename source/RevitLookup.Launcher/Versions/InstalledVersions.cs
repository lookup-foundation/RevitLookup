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

using System.Runtime.Versioning;
using Microsoft.Win32;
using RevitLookup.ServiceDefaults;
using RevitLookup.ServiceDefaults.Folders;

namespace RevitLookup.Launcher.Versions;

/// <summary>
///     Finds the installed versions of RevitLookup.
/// </summary>
internal static class InstalledVersions
{
    /// <summary>
    ///     The path of the registry key in which the installer of each version writes one value.
    /// </summary>
    /// <remarks>The name of the value is the year of Revit. The value is the full path of the command line.</remarks>
    public const string RegistryPath = $@"Software\{ProductFolderOptions.CompanyFolderName}\{ProductFolderOptions.DefaultName}\InstalledVersions";

    /// <summary>
    ///     The environment variable that replaces the installed versions in a development build.
    /// </summary>
    /// <example><c>2026=C:\RevitLookup\2026\Cli\RevitLookup.Cli.exe;2027=C:\RevitLookup\2027\Cli\RevitLookup.Cli.exe</c>.</example>
    public const string Variable = "REVITLOOKUP_VERSIONS";

    /// <summary>
    ///     Reads the versions that the installers registered.
    /// </summary>
    /// <returns>The versions, the latest one first.</returns>
    /// <remarks>An operating system without the registry has no installed versions.</remarks>
    public static IReadOnlyList<InstalledVersion> Read()
    {
        if (!BuildEnvironment.IsProduction && Environment.GetEnvironmentVariable(Variable) is { Length: > 0 } variable)
        {
            return Order(Parse(variable));
        }

        return OperatingSystem.IsWindows() ? Order([..Read(Registry.CurrentUser, RegistryPath), ..Read(Registry.LocalMachine, RegistryPath)]) : [];
    }

    /// <summary>
    ///     Reads the versions from a registry key.
    /// </summary>
    /// <param name="root">The key of the user or of the computer.</param>
    /// <param name="path">The path of the key with one value for each version.</param>
    /// <returns>The versions, or an empty list if the key doesn't exist.</returns>
    [SupportedOSPlatform("windows")]
    public static IReadOnlyList<InstalledVersion> Read(RegistryKey root, string path)
    {
        using var key = root.OpenSubKey(path);

        return key is null ? [] : Array.ConvertAll(key.GetValueNames(), name => new InstalledVersion(name, $"{key.GetValue(name)}"));
    }

    /// <summary>
    ///     Sorts the versions.
    /// </summary>
    /// <param name="versions">The versions of the user, then the versions of the computer.</param>
    /// <returns>The versions, the latest one first. If a year is installed twice, the list contains the first one.</returns>
    public static IReadOnlyList<InstalledVersion> Order(IEnumerable<InstalledVersion> versions)
    {
        return [..versions.DistinctBy(static version => version.Name).OrderByDescending(static version => version.Name, StringComparer.Ordinal)];
    }

    private static IEnumerable<InstalledVersion> Parse(string variable)
    {
        return variable
            .Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries)
            .Select(static entry => entry.Split('=', count: 2))
            .Select(static parts => new InstalledVersion(parts[0], parts[^1]));
    }
}
