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

namespace RevitLookup.Playground.Revit.Model.Units;

/// <summary>
///     Writes and reads lengths in the notation of Revit, for example <c>12' - 3 5/32"</c>.
/// </summary>
internal static partial class FeetInchNotation
{
    /// <summary>
    ///     The smallest difference between two texts in feet.
    /// </summary>
    public const double Accuracy = 1d / (InchesInFoot * PartsInInch);

    private const int InchesInFoot = 12;

    /// <summary>
    ///     The number of the smallest parts of an inch.
    /// </summary>
    /// <remarks>The imperial template of Revit writes lengths to <see href="https://github.com/DrunkOnJava/rvt-rs/blob/main/reports/element-framing/RE-445-project-display-units.md">1/32 of an inch</see>.</remarks>
    private const int PartsInInch = 32;

    /// <summary>
    ///     Creates the text of a length.
    /// </summary>
    /// <param name="feet">The length in feet.</param>
    /// <returns>The feet, the inches, and the shortest fraction of an inch.</returns>
    public static string Format(double feet)
    {
        var parts = (long)Math.Round(Math.Abs(feet) * InchesInFoot * PartsInInch, MidpointRounding.AwayFromZero);
        var (inches, numerator) = Math.DivRem(parts, PartsInInch);
        var denominator = (long)PartsInInch;

        while (numerator > 0 && long.IsEvenInteger(numerator))
        {
            numerator /= 2;
            denominator /= 2;
        }

        var sign = feet < 0 && parts > 0 ? "-" : string.Empty;
        var fraction = numerator > 0 ? $" {numerator}/{denominator}" : string.Empty;

        return string.Create(CultureInfo.InvariantCulture, $"{sign}{inches / InchesInFoot}' - {inches % InchesInFoot}{fraction}\"");
    }

    /// <summary>
    ///     Reads a length.
    /// </summary>
    /// <param name="text">The text of a person. A number without a mark is in feet.</param>
    /// <param name="feet">When this method returns, contains the length in feet if the text is a length.</param>
    /// <returns><see langword="true" /> if the text is a length; otherwise, <see langword="false" />.</returns>
    public static bool TryParse(string text, out double feet)
    {
        if (double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out feet))
        {
            return true;
        }

        if (Notation.Match(text) is not { Success: true } match)
        {
            return false;
        }

        var inches = Read("inches") + (match.Groups["denominator"].Success ? Read("numerator") / Read("denominator") : 0);
        feet = (Read("feet") + inches / InchesInFoot) * (match.Groups["sign"].Success ? -1 : 1);

        return double.IsFinite(feet);

        double Read(string name)
        {
            return match.Groups[name] is { Success: true, ValueSpan: var number } ? double.Parse(number, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture) : 0;
        }
    }

    [GeneratedRegex("""^(?=.*\d)\s*(?<sign>-)?\s*(?:(?<feet>\d+(?:\.\d+)?)\s*'\s*(?:-\s*)?)?(?:(?:(?<inches>\d+(?:\.\d+)?)(?:\s+(?<numerator>\d+)/(?<denominator>\d+))?|(?<numerator>\d+)/(?<denominator>\d+))\s*")?\s*$""")]
    private static partial Regex Notation { get; }
}
