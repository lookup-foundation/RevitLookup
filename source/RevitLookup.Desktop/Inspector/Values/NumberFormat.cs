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
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Desktop.Inspector.Values;

/// <summary>
///     Represents the format of the numbers in the texts of the values.
/// </summary>
/// <param name="DecimalDigitCount">The number of digits after the point, or <see langword="null" /> for all digits.</param>
internal readonly record struct NumberFormat(int? DecimalDigitCount)
{
    /// <summary>
    ///     The text between two coordinates and between two items.
    /// </summary>
    public const string Separator = ", ";

    /// <summary>
    ///     Gets the format with all digits.
    /// </summary>
    public static NumberFormat AllDigits => default;

    /// <summary>
    ///     Creates the text of a value.
    /// </summary>
    /// <param name="value">The value, whose kind determines the position of the numbers.</param>
    /// <returns>The text with the rounded numbers, or the same text if the value has no numbers.</returns>
    public string Format(InspectedValue value)
    {
        return Round(value, value.Text);
    }

    /// <summary>
    ///     Creates the text of a number that the window calculates.
    /// </summary>
    /// <param name="number">The number.</param>
    /// <returns>The text with the rounded number.</returns>
    public string Format(double number)
    {
        // A double has up to 15 digits of precision, and the calculation changes the digits after them
        // https://learn.microsoft.com/dotnet/fundamentals/runtime-libraries/system-double
        return Round(number.ToString("G15", CultureInfo.InvariantCulture));
    }

    /// <summary>
    ///     Rounds the numbers in a text of a value.
    /// </summary>
    /// <param name="value">The value, whose kind determines the position of the numbers.</param>
    /// <param name="text">The current or the previous text of the value.</param>
    /// <returns>The text with the rounded numbers, or the same text if the value has no numbers.</returns>
    public string Round(InspectedValue value, string text)
    {
        return DecimalDigitCount is null
            ? text
            : value switch
            {
                NumberValue => Round(text),
                QuantityValue quantity when quantity.FindUnit(text) is { } unit => $"{Round(text[..^unit.Length])}{unit}",
                VectorValue => string.Join(Separator, text.Split(Separator).Select(Round)),
                ObjectValue item => RoundEnd(item.Quantity, text),
                _ => text
            };
    }

    /// <summary>
    ///     Rounds the quantity at the end of the text of an object.
    /// </summary>
    /// <param name="quantity">The quantity of the object, or <see langword="null" /> if the object has none.</param>
    /// <param name="text">The current or the previous text of the object, for example <c>PlanarFace, 12.5 m²</c>.</param>
    /// <returns>The text with the rounded quantity, or the same text if the object has no quantity.</returns>
    public string RoundEnd(QuantityValue? quantity, string text)
    {
        if (quantity is null)
        {
            return text;
        }

        var quantityStart = text.LastIndexOf(Separator, StringComparison.Ordinal) is >= 0 and var index ? index + Separator.Length : 0;

        return $"{text[..quantityStart]}{Round(quantity, text[quantityStart..])}";
    }

    /// <summary>
    ///     Joins the texts of the first items of a collection.
    /// </summary>
    /// <param name="collection">The collection.</param>
    /// <returns>The texts with the rounded quantities.</returns>
    public string JoinItems(CollectionValue collection)
    {
        var format = this;

        return string.Join(Separator, collection.FirstItems.Select((text, index) => format.RoundEnd(collection.FirstQuantities?[index], text)));
    }

    /// <summary>
    ///     Joins the texts of quantities.
    /// </summary>
    /// <param name="quantities">The quantities.</param>
    /// <param name="separator">The text between two quantities.</param>
    /// <returns>The rounded numbers with their common unit at the end, for example <c>6000 × 200 mm</c>, or the complete texts if a unit is a part of each number.</returns>
    public string JoinQuantities(IReadOnlyList<QuantityValue> quantities, string separator)
    {
        var texts = quantities.Select(Format).ToArray();

        return quantities[0].FindUnit(texts[0]) is { } unit && texts.All(text => text.EndsWith(unit, StringComparison.Ordinal))
            ? $"{string.Join(separator, texts.Select(text => text[..^unit.Length]))}{unit}"
            : string.Join(separator, texts);
    }

    /// <summary>
    ///     Rounds the numbers in the previous text of a value.
    /// </summary>
    /// <param name="value">The current value.</param>
    /// <param name="previousText">The previous text.</param>
    /// <returns>The text with the rounded numbers, or with all digits if the current value has the same rounded text.</returns>
    public string RoundPrevious(InspectedValue value, string previousText)
    {
        var roundedText = Round(value, previousText);

        return roundedText == Format(value) ? previousText : roundedText;
    }

    /// <summary>
    ///     Rounds a number.
    /// </summary>
    /// <param name="number">The text of the number.</param>
    /// <returns>The rounded number without zeros at the end, or the same text if it has no more digits or isn't a decimal number.</returns>
    /// <remarks>If the rounding of a small number results in zero, the digits count from the first digit that isn't zero: with two digits, 0.0005233 becomes 0.00052.</remarks>
    public string Round(string number)
    {
        if (DecimalDigitCount is not { } count || !decimal.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out var value))
        {
            return number;
        }

        var roundedValue = decimal.Round(value, count, MidpointRounding.AwayFromZero);

        if (roundedValue == 0 && double.Parse(number, NumberStyles.Float, CultureInfo.InvariantCulture) is not 0 and var smallNumber)
        {
            return smallNumber.ToString($"G{Math.Max(count, 1)}", CultureInfo.InvariantCulture);
        }

        return roundedValue == value ? number : roundedValue.ToString("0.###############", CultureInfo.InvariantCulture);
    }
}
