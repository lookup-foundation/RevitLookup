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

using RevitLookup.Cli.Background;

namespace RevitLookup.Cli.Sessions;

/// <summary>
///     Finds the versions of Revit whose background process has a pipe.
/// </summary>
internal static class RunningVersions
{
    /// <summary>
    ///     Finds the versions by the names of the pipes.
    /// </summary>
    /// <returns>The years, the latest one first.</returns>
    /// <remarks>On Linux and macOS, the result can contain the version of a crashed process, because the file of its pipe still exists.</remarks>
    public static IReadOnlyList<string> Find()
    {
        // .NET creates a pipe as a file, on Linux and macOS in the temporary folder
        var (folder, prefix) = OperatingSystem.IsWindows() ? (@"\\.\pipe\", string.Empty) : (Path.GetTempPath(), "CoreFxPipe_");

        return
        [
            ..Directory.EnumerateFiles(folder, $"{prefix}RevitLookup.*")
                .Select(path => FindVersion(Path.GetFileName(path)[prefix.Length..]))
                .OfType<string>()
                .OrderDescending(StringComparer.Ordinal)
        ];
    }

    private static string? FindVersion(string pipeName)
    {
        return pipeName.Split('.') is [_, { Length: > 0 } version, ..] && pipeName == BackgroundPipeName.Create(version) ? version : null;
    }
}
