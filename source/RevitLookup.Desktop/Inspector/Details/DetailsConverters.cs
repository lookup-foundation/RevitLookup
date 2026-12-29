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

using System.Text.RegularExpressions;
using Avalonia.Data.Converters;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Contains the converters of the texts in the pane.
/// </summary>
internal static partial class DetailsConverters
{
    private const string LineBreak = "\u200B";

    /// <summary>
    ///     A word joiner. A text has no line break before or after it.
    /// </summary>
    private const string WordJoiner = "\u2060";

    /// <summary>
    ///     Gets the converter that permits a line break inside the name of a type, a declaration, or a path.
    /// </summary>
    /// <remarks>
    ///     The pane is narrower than these texts, which have no spaces.
    ///     A decimal number and a length in feet and fractional inches remain on one line.
    /// </remarks>
    public static IValueConverter BreakableText { get; } = new FuncValueConverter<string, string?>(AddLineBreaks);

    /// <summary>
    ///     Removes the invisible characters that <see cref="BreakableText" /> adds.
    /// </summary>
    /// <param name="text">The text from the pane.</param>
    /// <returns>The original text.</returns>
    public static string RemoveLineBreaks(string text)
    {
        return text.Replace(LineBreak, string.Empty).Replace(WordJoiner, string.Empty);
    }

    private static string? AddLineBreaks(string? text)
    {
        var breakableText = text?
            .Replace(".", $".{LineBreak}")
            .Replace("\\", $"\\{LineBreak}")
            .Replace("/", $"/{LineBreak}")
            .Replace("_", $"_{LineBreak}")
            .Replace("(", $"({LineBreak}")
            .Replace($"({LineBreak})", "()");

        return breakableText is null ? null : NumberPattern.Replace(breakableText, static number => number.Value.Replace(LineBreak, string.Empty).Replace(" ", $" {WordJoiner}"));
    }

    [GeneratedRegex("""(?:\d+' ?- ?)?\d+(?: \d+(?=/))?(?:[./]\u200B\d+)*(?:"? ×)?""", RegexOptions.CultureInvariant)]
    private static partial Regex NumberPattern { get; }
}
