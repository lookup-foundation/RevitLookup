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

namespace RevitLookup.Desktop.Objects.Copying;

/// <summary>
///     Joins the texts of several rows for the clipboard.
/// </summary>
internal static class CopyText
{
    /// <summary>
    ///     Joins the texts of the rows.
    /// </summary>
    /// <param name="texts">The text of each row, or <see langword="null" /> for a row without the text.</param>
    /// <returns>One line for each text.</returns>
    /// <remarks>A single text has its own line breaks. In several texts, a space replaces each line break.</remarks>
    public static string Join(IEnumerable<string?> texts)
    {
        return texts.OfType<string>().Where(text => text.Length > 0).ToArray() switch
        {
            [var text] => text,
            var lines => string.Join(Environment.NewLine, lines.Select(line => line.ReplaceLineEndings(" ")))
        };
    }
}
