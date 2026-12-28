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

using Avalonia.Data.Converters;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Contains the converters of the texts in the pane.
/// </summary>
internal static class DetailsConverters
{
    private const string LineBreak = "\u200B";

    /// <summary>
    ///     Gets the converter that permits a line break inside the name of a type, a declaration, or a path.
    /// </summary>
    /// <remarks>The pane is narrower than these texts, which have no spaces.</remarks>
    public static IValueConverter BreakableText { get; } = new FuncValueConverter<string, string?>(AddLineBreaks);

    /// <summary>
    ///     Removes the invisible characters that <see cref="BreakableText" /> adds.
    /// </summary>
    /// <param name="text">The text from the pane.</param>
    /// <returns>The original text.</returns>
    public static string RemoveLineBreaks(string text)
    {
        return text.Replace(LineBreak, string.Empty);
    }

    private static string? AddLineBreaks(string? text)
    {
        return text?
            .Replace(".", $".{LineBreak}")
            .Replace("\\", $"\\{LineBreak}")
            .Replace("/", $"/{LineBreak}")
            .Replace("_", $"_{LineBreak}")
            .Replace("(", $"({LineBreak}")
            .Replace($"({LineBreak})", "()");
    }
}
