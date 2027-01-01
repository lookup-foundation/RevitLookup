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
///     Contains extension members for <see cref="InspectedValue" />.
/// </summary>
internal static class InspectedValueExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="InspectedValue" />.
    /// </summary>
    /// <param name="value">The value.</param>
    extension(InspectedValue value)
    {
        /// <summary>
        ///     Gets the identifier of the object, the collection, or the image that the value opens, or <see langword="null" />.
        /// </summary>
        public string? ObjectId => value switch
        {
            ObjectValue objectValue => objectValue.ObjectId,
            CollectionValue collection => collection.ObjectId,
            ImageValue image => image.ObjectId,
            _ => null
        };

        /// <summary>
        ///     Gets a value indicating whether the text or the picture depends on the units.
        /// </summary>
        public bool HasUnits => value is QuantityValue or ObjectValue { Quantity: not null } or CollectionValue { FirstQuantities: not null } or VectorValue { Quantities: not null };

        /// <summary>
        ///     Gets the text with all significant digits of the number.
        /// </summary>
        /// <remarks>
        ///     A <see cref="double" /> has <see href="https://learn.microsoft.com/dotnet/fundamentals/runtime-libraries/system-double">up to 15 decimal digits of precision</see>.
        ///     A unit without a symbol has its own notation, for example feet and fractional inches.
        /// </remarks>
        public string CompleteText => value switch
        {
            QuantityValue quantity when quantity.FindUnit(quantity.Text) is { } unit => string.Create(CultureInfo.InvariantCulture, $"{quantity.Value:G15}{unit}"),
            ObjectValue { Quantity: { } quantity } when value.Text.EndsWith(quantity.Text, StringComparison.Ordinal) => $"{value.Text[..^quantity.Text.Length]}{quantity.CompleteText}",
            _ => value.Text
        };
    }

    /// <summary>
    ///     Defines extensions for <see cref="QuantityValue" />.
    /// </summary>
    /// <param name="quantity">The quantity.</param>
    extension(QuantityValue quantity)
    {
        /// <summary>
        ///     Finds the unit after the decimal number in a text of the quantity.
        /// </summary>
        /// <param name="text">The current or the previous text.</param>
        /// <returns>The unit with the space before it, or <see langword="null" /> if the text contains another notation, for example feet and fractional inches.</returns>
        public string? FindUnit(string text)
        {
            if (!text.EndsWith(quantity.Unit, StringComparison.Ordinal))
            {
                return null;
            }

            var number = text.AsSpan(..^quantity.Unit.Length).TrimEnd();

            return double.TryParse(number, NumberStyles.Float, CultureInfo.InvariantCulture, out _) ? text[number.Length..] : null;
        }
    }
}
