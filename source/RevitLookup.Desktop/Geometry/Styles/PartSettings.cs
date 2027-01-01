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

using System.Text.Json.Serialization;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Geometry.Styles.Definitions;

namespace RevitLookup.Desktop.Geometry.Styles;

/// <summary>
///     Represents the changes of a person to one part of a shape.
/// </summary>
internal sealed record PartSettings
{
    /// <summary>
    ///     Gets or initializes the part.
    /// </summary>
    public ShapePart Part { get; init; } = ShapePart.UnknownFutureValue;

    /// <summary>
    ///     Gets or initializes the color for a light background in the form <c>#RRGGBB</c>, or <see langword="null" /> for the default.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? LightColor { get; init; }

    /// <summary>
    ///     Gets or initializes the color for a dark background in the form <c>#RRGGBB</c>, or <see langword="null" /> for the default.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? DarkColor { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the shape contains the part.
    /// </summary>
    public bool IsVisible { get; init; } = true;

    /// <summary>
    ///     Gets the color of a set.
    /// </summary>
    /// <param name="colorSet">The set.</param>
    /// <returns>The color, or <see langword="null" /> for the default.</returns>
    public string? GetColor(ColorSet colorSet)
    {
        return colorSet == ColorSet.Light ? LightColor : DarkColor;
    }

    /// <summary>
    ///     Creates a copy with another color of a set.
    /// </summary>
    /// <param name="colorSet">The set.</param>
    /// <param name="color">The color, or <see langword="null" /> for the default.</param>
    /// <returns>The copy.</returns>
    public PartSettings WithColor(ColorSet colorSet, string? color)
    {
        return colorSet == ColorSet.Light ? this with { LightColor = color } : this with { DarkColor = color };
    }
}
