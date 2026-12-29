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
using System.Text.RegularExpressions;

namespace RevitLookup.Desktop.About.Releases;

/// <summary>
///     Reads the notes of the releases from the changelog.
/// </summary>
internal static partial class ReleaseNotes
{
    private const string ReleasePrefix = "# ";

    [GeneratedRegex(@"\*\*(?<name>.+?)\*\*")]
    private static partial Regex NamePattern { get; }

    /// <summary>
    ///     Reads the releases of the last year from the changelog of the running version.
    /// </summary>
    /// <returns>The releases from the latest one.</returns>
    public static IReadOnlyList<Release> ReadChangelog()
    {
        using var reader = new StreamReader(typeof(ReleaseNotes).Assembly.GetManifestResourceStream("CHANGELOG.md")!);

        return ParseChangelog(reader);
    }

    /// <summary>
    ///     Reads the releases of the last year from a changelog.
    /// </summary>
    /// <param name="reader">The changelog, in which a heading of the first level starts a release.</param>
    /// <returns>The releases from the latest one.</returns>
    /// <remarks>The year is the number before the first point in the name of a release. A release without a year, for example <c>Unreleased</c>, belongs to the same year as its neighbors.</remarks>
    public static IReadOnlyList<Release> ParseChangelog(TextReader reader)
    {
        List<Release> releases = [];
        List<string> lines = [];
        string? name = null;
        int? latestYear = null;

        while (reader.ReadLine() is { } line)
        {
            if (!line.StartsWith(ReleasePrefix, StringComparison.Ordinal))
            {
                lines.Add(line);
                continue;
            }

            if (!TryAddRelease())
            {
                return releases;
            }

            // The first heading is the title of the document, and a date can precede a name
            name = NamePattern.Match(line).Groups["name"] is { Success: true } group ? group.Value : null;
            lines = [];
        }

        TryAddRelease();

        return releases;

        bool TryAddRelease()
        {
            if (name is null)
            {
                return true;
            }

            var year = FindYear(name);
            latestYear ??= year;

            if (year is not null && year != latestYear)
            {
                return false;
            }

            releases.Add(new Release(name) { Notes = string.Join('\n', lines) });

            return true;
        }
    }

    private static int? FindYear(string name)
    {
        return int.TryParse(name.Split('.')[0], NumberStyles.None, CultureInfo.InvariantCulture, out var year) ? year : null;
    }
}
