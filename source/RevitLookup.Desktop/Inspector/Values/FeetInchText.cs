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

namespace RevitLookup.Desktop.Inspector.Values;

/// <summary>
///     Creates the texts of calculated lengths in feet and fractional inches, for example <c>12' - 3 5/32"</c>.
/// </summary>
internal static class FeetInchText
{
    private const int InchesInFoot = 12;

    /// <summary>
    ///     Finds the fraction of an inch in the text of a quantity.
    /// </summary>
    /// <param name="text">The text from Revit.</param>
    /// <returns>The denominator, 1 for whole inches, or <see langword="null" /> if the text has another notation.</returns>
    public static int? FindDenominator(string text)
    {
        var feetLength = text.IndexOf('\'');
        if (feetLength < 0 || !int.TryParse(text.AsSpan(0, feetLength), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out _))
        {
            return null;
        }

        var denominatorIndex = text.LastIndexOf('/') + 1;

        return denominatorIndex > 0 && int.TryParse(text.AsSpan(denominatorIndex).TrimEnd('"'), NumberStyles.None, CultureInfo.InvariantCulture, out var denominator) && denominator > 0 ? denominator : 1;
    }

    /// <summary>
    ///     Creates the text of a length.
    /// </summary>
    /// <param name="feet">The length in feet.</param>
    /// <param name="denominator">The denominator of the smallest fraction of an inch.</param>
    /// <returns>The feet with separators of the thousands, the inches, and the shortest fraction of an inch.</returns>
    public static string Format(double feet, int denominator)
    {
        var parts = (long)Math.Round(Math.Abs(feet) * InchesInFoot * denominator, MidpointRounding.AwayFromZero);
        var (inches, numerator) = Math.DivRem(parts, denominator);

        while (numerator > 0 && long.IsEvenInteger(numerator) && int.IsEvenInteger(denominator))
        {
            numerator /= 2;
            denominator /= 2;
        }

        var sign = feet < 0 && parts > 0 ? "-" : string.Empty;
        var fraction = numerator > 0 ? $" {numerator}/{denominator}" : string.Empty;

        return string.Create(CultureInfo.InvariantCulture, $"{sign}{inches / InchesInFoot:N0}' - {inches % InchesInFoot}{fraction}\"");
    }
}
