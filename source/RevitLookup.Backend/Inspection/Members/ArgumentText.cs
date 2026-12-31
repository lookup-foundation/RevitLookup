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

namespace RevitLookup.Backend.Inspection.Members;

/// <summary>
///     Reads the numbers in the text of an argument.
/// </summary>
internal static class ArgumentText
{
    /// <summary>
    ///     Reads the ID of an element or of a category.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The ID, or <see langword="null" /> if the text isn't a whole number.</returns>
    public static long? ParseId(string text)
    {
        return long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var id) ? id : null;
    }

    /// <summary>
    ///     Reads the coordinates of a vector.
    /// </summary>
    /// <param name="text">The numbers with commas between them, for example <c>0, 0, 1</c> or <c>(0, 0, 1)</c>.</param>
    /// <returns>The coordinates, or an empty array if one of the parts isn't a number.</returns>
    public static double[] ParseCoordinates(string text)
    {
        var parts = (text is ['(', .., ')'] ? text[1..^1] : text).Split(',');
        var coordinates = new double[parts.Length];

        for (var i = 0; i < parts.Length; i++)
        {
            if (!double.TryParse(parts[i], NumberStyles.Float, CultureInfo.InvariantCulture, out coordinates[i]))
            {
                return [];
            }
        }

        return coordinates;
    }
}
