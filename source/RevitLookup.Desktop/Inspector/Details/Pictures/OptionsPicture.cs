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

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents the values that a member accepts.
/// </summary>
internal sealed record OptionsPicture : Picture
{
    /// <summary>
    ///     The number of the visible values.
    /// </summary>
    private const int MaxOptionCount = 12;

    /// <summary>
    ///     Gets the visible values.
    /// </summary>
    /// <remarks>The current value is always among them.</remarks>
    public required IReadOnlyList<OptionItem> Options { get; init; }

    /// <summary>
    ///     Gets the text with the number of the other values, or <see langword="null" /> if all values are visible.
    /// </summary>
    public required string? OtherOptions { get; init; }

    /// <summary>
    ///     Creates an <see cref="OptionsPicture" /> from the names of an enumeration.
    /// </summary>
    /// <param name="options">The names.</param>
    /// <param name="value">The value of the member.</param>
    /// <returns>The <see cref="OptionsPicture" />, or <see langword="null" /> if the value isn't one of the names.</returns>
    public static OptionsPicture? Create(IReadOnlyList<string> options, InspectedValue value)
    {
        // The text of several flags lists their names
        var currentOptions = value is EnumValue enumeration ? enumeration.Name.Split(", ") : [value.Text];
        if (!currentOptions.All(options.Contains))
        {
            return null;
        }

        var items = options.Select(option => new OptionItem { Name = option, IsCurrent = currentOptions.Contains(option) });
        var visibleItems = options.Count > MaxOptionCount ? items.OrderByDescending(item => item.IsCurrent).Take(MaxOptionCount) : items;
        var otherCount = options.Count - MaxOptionCount;

        return new OptionsPicture
        {
            Options = visibleItems.ToArray(),
            OtherOptions = otherCount switch
            {
                <= 0 => null,
                1 => "And 1 other value",
                _ => string.Create(CultureInfo.InvariantCulture, $"And {otherCount:N0} other values")
            }
        };
    }
}

/// <summary>
///     Represents a value that a member accepts.
/// </summary>
internal sealed record OptionItem
{
    /// <summary>
    ///     Gets the name of the value.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the member returned the value.
    /// </summary>
    public required bool IsCurrent { get; init; }
}
