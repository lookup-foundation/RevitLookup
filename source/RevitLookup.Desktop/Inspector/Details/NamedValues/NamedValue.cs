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

using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Inspector.Details.NamedValues;

/// <summary>
///     Represents a value that the details show beside its name.
/// </summary>
internal sealed record NamedValue
{
    /// <summary>
    ///     Gets the name.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets the text of the value, or <see langword="null" /> if Revit hasn't returned it.
    /// </summary>
    public required string? Text { get; init; }

    /// <summary>
    ///     Gets the text with all digits, or <see langword="null" /> if <see cref="Text" /> contains no rounded number.
    /// </summary>
    public string? CompleteText { get; init; }

    /// <summary>
    ///     Creates a named value with a quantity.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="quantity">The quantity.</param>
    /// <param name="numberFormat">The format of the numbers.</param>
    /// <returns>The named value.</returns>
    public static NamedValue CreateQuantity(string name, QuantityValue quantity, NumberFormat numberFormat)
    {
        return CreateRounded(name, quantity.Text, numberFormat.Format(quantity));
    }

    /// <summary>
    ///     Creates a named value with several quantities.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="quantities">The quantities.</param>
    /// <param name="separator">The text between two quantities.</param>
    /// <param name="numberFormat">The format of the numbers.</param>
    /// <returns>The named value. The unit follows the last number if all quantities have the same one.</returns>
    public static NamedValue CreateQuantities(string name, IReadOnlyList<QuantityValue> quantities, string separator, NumberFormat numberFormat)
    {
        return CreateRounded(name, NumberFormat.AllDigits.JoinQuantities(quantities, separator), numberFormat.JoinQuantities(quantities, separator));
    }

    /// <summary>
    ///     Creates a named value with rounded numbers.
    /// </summary>
    /// <param name="name">The name.</param>
    /// <param name="completeText">The text with all digits.</param>
    /// <param name="text">The text with the rounded numbers.</param>
    /// <returns>The named value.</returns>
    public static NamedValue CreateRounded(string name, string completeText, string text)
    {
        return new NamedValue { Name = name, Text = text, CompleteText = text == completeText ? null : completeText };
    }
}
