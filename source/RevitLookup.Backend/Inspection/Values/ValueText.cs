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
using System.Drawing;
using System.Globalization;

namespace RevitLookup.Backend.Inspection.Values;

/// <summary>
///     Formats the values of .NET independently of the language of Windows.
/// </summary>
internal static class ValueText
{
    /// <summary>
    ///     The text of <see langword="null" />.
    /// </summary>
    public const string Null = "null";

    /// <summary>
    ///     The number of the decimal digits that a <see cref="double" /> preserves.
    /// </summary>
    private const int MaxDigitCount = 15;

    /// <summary>
    ///     The format of a date without the zeros at the end of its fraction.
    /// </summary>
    private const string DateFormat = "yyyy-MM-ddTHH:mm:ss.FFFFFFFK";

    /// <summary>
    ///     Formats a value.
    /// </summary>
    /// <param name="value">The value.</param>
    /// <returns>A number with a decimal point, a date in the format ISO 8601, or the text of another value.</returns>
    public static string Format(object? value)
    {
        return value switch
        {
            null => Null,
            true => "true",
            false => "false",
            double number => FormatNumber(number),
            float number => number.ToString("R", CultureInfo.InvariantCulture),
            DateTime or DateTimeOffset => ((IFormattable)value).ToString(DateFormat, CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(format: null, CultureInfo.InvariantCulture),
            // An override of ToString can return null
            // ReSharper disable once NullCoalescingConditionIsAlwaysNotNullAccordingToAPIContract
            _ => value.ToString() ?? string.Empty
        };
    }

    /// <summary>
    ///     Formats a number with the digits that identify it.
    /// </summary>
    /// <param name="number">The number.</param>
    /// <returns>The shortest text that a parser converts to the same number. Negative zero has the text <c>0</c>.</returns>
    public static string FormatNumber(double number)
    {
        return number == 0 ? "0" : number.ToString("R", CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     Formats a number that a conversion of units returned.
    /// </summary>
    /// <param name="number">The converted number.</param>
    /// <returns>The number with 15 significant digits.</returns>
    /// <remarks>
    ///     A <see cref="double" /> has <see href="https://learn.microsoft.com/dotnet/fundamentals/runtime-libraries/system-double">up to 15 decimal digits of precision</see>.
    ///     The conversion changes the digits after them.
    /// </remarks>
    public static string FormatConvertedNumber(double number)
    {
        return number == 0 ? "0" : number.ToString("G15", CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     Removes the digits that the subtraction of two coordinates changes.
    /// </summary>
    /// <param name="difference">The difference.</param>
    /// <param name="coordinate">The coordinate with the larger absolute value, or zero for a number that isn't a difference.</param>
    /// <returns>The rounded difference.</returns>
    /// <remarks>
    ///     A coordinate has <see href="https://learn.microsoft.com/dotnet/fundamentals/runtime-libraries/system-double">up to 15 decimal digits of precision</see>.
    ///     The difference is as precise as the longer coordinate.
    /// </remarks>
    public static double RoundDifference(double difference, double coordinate)
    {
        var integerDigitCount = (int)Math.Log10(Math.Max(Math.Abs(coordinate), 1)) + 1;

        return coordinate == 0 ? difference : Math.Round(difference, Math.Max(MaxDigitCount - integerDigitCount, 0));
    }

    /// <summary>
    ///     Formats a number with its unit.
    /// </summary>
    /// <param name="number">The converted number.</param>
    /// <param name="symbol">The symbol of the unit.</param>
    /// <returns>The number, a space, and the symbol. A degree, a foot, and an inch have no space.</returns>
    /// <remarks>The <see href="https://www.bipm.org/en/publications/si-brochure">SI Brochure</see> defines the space and its exceptions in the section 5.4.3.</remarks>
    public static string FormatQuantity(double number, string symbol)
    {
        return symbol is "°" or "'" or "\"" ? $"{FormatConvertedNumber(number)}{symbol}" : $"{FormatConvertedNumber(number)} {symbol}";
    }

    /// <summary>
    ///     Formats a color as a hexadecimal code.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <returns>The code, for example <c>#0A141E</c>. The code of a translucent color starts with its alpha channel, for example <c>#800A141E</c>.</returns>
    public static string FormatColor(Color color)
    {
        return color.A is byte.MaxValue ? $"#{color.R:X2}{color.G:X2}{color.B:X2}" : $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    /// <summary>
    ///     Joins the texts of an object.
    /// </summary>
    /// <param name="text">The name or the description, or <see langword="null" /> if the object has none.</param>
    /// <param name="quantityText">The text of the quantity, or <see langword="null" /> if the object has none.</param>
    /// <returns>Both texts with a comma between them, one of them, or <see langword="null" />.</returns>
    [return: NotNullIfNotNull(nameof(text))]
    public static string? Join(string? text, string? quantityText)
    {
        return text is null || quantityText is null ? text ?? quantityText : $"{text}, {quantityText}";
    }

    /// <summary>
    ///     Limits the length of a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="maxLength">The maximum number of characters.</param>
    /// <returns>The start of the text without a divided surrogate pair.</returns>
    public static string Limit(string text, int maxLength)
    {
        if (text.Length <= maxLength)
        {
            return text;
        }

        var length = maxLength > 0 && char.IsHighSurrogate(text[maxLength - 1]) ? maxLength - 1 : maxLength;

        return text[..length];
    }
}
