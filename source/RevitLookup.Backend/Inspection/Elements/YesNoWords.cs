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

namespace RevitLookup.Backend.Inspection.Elements;

/// <summary>
///     Represents the two values of a Yes/No parameter in the language of Revit.
/// </summary>
/// <param name="Yes">The word for the number 1.</param>
/// <param name="No">The word for the number 0.</param>
internal sealed record YesNoWords(string Yes, string No)
{
    /// <summary>
    ///     Gets the words that every language of Revit accepts in a request.
    /// </summary>
    public static YesNoWords English { get; } = new("Yes", "No");

    /// <summary>
    ///     Finds the words in the label of the data type.
    /// </summary>
    /// <param name="label">The label, for example <c>Yes/No</c> or <c>Ja/Nein</c>.</param>
    /// <returns>The words, or <see cref="English" /> if the label doesn't contain two words with a slash between them.</returns>
    public static YesNoWords Parse(string label)
    {
        return label.Split('/') is [var yes, var no] && !string.IsNullOrWhiteSpace(yes) && !string.IsNullOrWhiteSpace(no) ? new YesNoWords(yes.Trim(), no.Trim()) : English;
    }

    /// <summary>
    ///     Converts a word to the number that Revit stores.
    /// </summary>
    /// <param name="word">The word.</param>
    /// <returns>1 or 0, or <see langword="null" /> if the word is neither <see cref="Yes" /> nor <see cref="No" />.</returns>
    public int? FindNumber(string word)
    {
        return word switch
        {
            _ when word == Yes => 1,
            _ when word == No => 0,
            _ => null
        };
    }
}
