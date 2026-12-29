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
///     Reads the notes of the releases from Markdown.
/// </summary>
/// <remarks>The images are absent from the result.</remarks>
internal static partial class ReleaseNotes
{
    private const string ReleasePrefix = "# ";
    private const string BulletPrefix = "- ";

    [GeneratedRegex(@"\*\*(?<strong>.+?)\*\*|`(?<code>[^`]+)`|\[(?<name>[^\]]+)\]\((?<link>https://[^)\s]+)\)|(?<issue>https://github\.com/\S+/(?:issues|pull)/(?<number>\d+))|(?<address>https://\S+[^\s.,;:)])")]
    private static partial Regex PartPattern { get; }

    [GeneratedRegex(@"!\[[^\]]*\]\([^)]*\)")]
    private static partial Regex ImagePattern { get; }

    [GeneratedRegex(@"</?br\s*/?>")]
    private static partial Regex LineBreakPattern { get; }

    [GeneratedRegex(@"\\(?<character>[\\`*_{}\[\]<>()#+\-.!|])")]
    private static partial Regex EscapePattern { get; }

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
            name = PartPattern.Match(line).Groups["strong"] is { Success: true } group ? group.Value : null;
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

            releases.Add(new Release(name, ParseBlocks(lines)));

            return true;
        }
    }

    /// <summary>
    ///     Reads the notes of one release.
    /// </summary>
    /// <param name="text">The notes in Markdown.</param>
    /// <returns>The blocks in the order of the text.</returns>
    /// <remarks>A heading of the first level with the name of the release is absent from the result.</remarks>
    public static IReadOnlyList<NoteBlock> Parse(string text)
    {
        return ParseBlocks(text.ReplaceLineEndings("\n").Split('\n').Where(line => !line.StartsWith(ReleasePrefix, StringComparison.Ordinal)));
    }

    private static List<NoteBlock> ParseBlocks(IEnumerable<string> lines)
    {
        List<NoteBlock> blocks = [];
        var isParagraphOpen = false;

        foreach (var line in lines)
        {
            var hasLineBreak = LineBreakPattern.IsMatch(line);
            var content = ImagePattern.Replace(LineBreakPattern.Replace(line, string.Empty), string.Empty).Trim();

            if (content.Length == 0)
            {
                // A line with only an image doesn't end a list item
                isParagraphOpen &= line.Trim().Length > 0;
                continue;
            }

            if (content.StartsWith('#'))
            {
                blocks.Add(new NoteBlock(NoteKind.Heading, ParseParts(content.TrimStart('#').TrimStart())));
                isParagraphOpen = false;
            }
            else if (content.StartsWith(BulletPrefix, StringComparison.Ordinal))
            {
                blocks.Add(new NoteBlock(NoteKind.Bullet, ParseParts(content[BulletPrefix.Length..])));
                isParagraphOpen = true;
            }
            else if (isParagraphOpen && blocks is [.., { IsHeading: false } last])
            {
                blocks[^1] = last with { Parts = [.. last.Parts, new NotePart(" "), .. ParseParts(content)] };
                isParagraphOpen = last.IsBullet || !hasLineBreak;
            }
            else
            {
                blocks.Add(new NoteBlock(NoteKind.Text, ParseParts(content)));
                isParagraphOpen = !hasLineBreak;
            }
        }

        return blocks;
    }

    private static List<NotePart> ParseParts(string text)
    {
        List<NotePart> parts = [];
        var position = 0;

        foreach (Match match in PartPattern.Matches(text))
        {
            AddText(text[position..match.Index]);
            position = match.Index + match.Length;

            var groups = match.Groups;
            parts.Add(groups switch
            {
                _ when groups["strong"].Success => new NotePart(groups["strong"].Value) { IsStrong = true },
                _ when groups["code"].Success => new NotePart(groups["code"].Value) { IsStrong = true },
                _ when groups["name"].Success => new NotePart(groups["name"].Value.Trim('`')) { Link = new Uri(groups["link"].Value) },
                _ when groups["issue"].Success => new NotePart($"#{groups["number"].Value}") { Link = new Uri(groups["issue"].Value) },
                _ => new NotePart(groups["address"].Value) { Link = new Uri(groups["address"].Value) }
            });
        }

        AddText(text[position..]);

        return parts;

        void AddText(string value)
        {
            if (value.Length > 0)
            {
                parts.Add(new NotePart(EscapePattern.Replace(value, "${character}")));
            }
        }
    }

    private static int? FindYear(string name)
    {
        return int.TryParse(name.Split('.')[0], NumberStyles.None, CultureInfo.InvariantCulture, out var year) ? year : null;
    }
}
