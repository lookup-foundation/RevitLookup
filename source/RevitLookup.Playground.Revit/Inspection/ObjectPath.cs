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

using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;

namespace RevitLookup.Playground.Revit.Inspection;

/// <summary>
///     Represents a path from Revit to an object or from an object to its member, for example <c>850211.WallType.Parameters["Width"]</c>.
/// </summary>
internal sealed partial class ObjectPath
{
    private readonly string _text;

    private ObjectPath(string text, PathPart[] parts)
    {
        _text = text;
        Parts = parts;
    }

    /// <summary>
    ///     Gets the parts of the path.
    /// </summary>
    public PathPart[] Parts { get; }

    /// <summary>
    ///     Parses a path.
    /// </summary>
    /// <param name="text">The text of the path.</param>
    /// <param name="path">When this method returns, contains the path if the text is valid.</param>
    /// <returns><see langword="true" /> if the text is a path; otherwise, <see langword="false" />.</returns>
    public static bool TryParse(string text, [NotNullWhen(true)] out ObjectPath? path)
    {
        var parts = new List<PathPart>();
        var position = 0;
        while (position < text.Length && PartPattern.Match(text, position) is { Success: true } match)
        {
            parts.Add(new PathPart(match.Value.TrimStart('.'), GetName(match), position + match.Length) { IsIndex = !match.Groups["member"].Success });
            position += match.Length;
        }

        path = parts.Count > 0 && position == text.Length ? new ObjectPath(text, parts.ToArray()) : null;

        return path is not null;
    }

    /// <summary>
    ///     Returns the start of the path.
    /// </summary>
    /// <param name="partCount">The number of the parts.</param>
    /// <returns>The text of the parts.</returns>
    public string GetStart(int partCount)
    {
        return _text[..Parts[partCount - 1].End];
    }

    private static string GetName(Match match)
    {
        return match.Groups["member"].Success ? match.Groups["member"].Value
            : match.Groups["key"].Success ? EscapePattern.Replace(match.Groups["key"].Value, "$1")
            : match.Groups["index"].Value;
    }

    /// <summary>
    ///     Matches a member with optional empty parentheses, a key in quotes, or a number in brackets.
    /// </summary>
    [GeneratedRegex("""\G(?:\.?(?<member>[^.\[\]()"]+)(?:\(\))?|\["(?<key>(?:[^"\\]|\\.)*)"\]|\[(?<index>\d+)\])""", RegexOptions.CultureInvariant)]
    private static partial Regex PartPattern { get; }

    /// <summary>
    ///     Matches a character of a key with the backslash before it.
    /// </summary>
    [GeneratedRegex("""\\(.)""", RegexOptions.CultureInvariant)]
    private static partial Regex EscapePattern { get; }
}
