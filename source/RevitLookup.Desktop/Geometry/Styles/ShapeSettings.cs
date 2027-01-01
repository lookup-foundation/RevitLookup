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
///     Represents the changes of a person to the style of one kind of geometry.
/// </summary>
/// <remarks>A property that is <see langword="null" /> has the default of <see cref="ShapeDefinition" />.</remarks>
internal sealed record ShapeSettings
{
    /// <summary>
    ///     Gets or initializes the transparency of the surfaces.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? TransparencyPercent { get; init; }

    /// <summary>
    ///     Gets or initializes the distance between a face or a mesh and its drawing.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? ExtrusionMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the diameter of the tube around a curve.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? DiameterMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the length of an axis of a point.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public double? AxisLengthMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the size of the drawing of a solid relative to the solid.
    /// </summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? ScalePercent { get; init; }

    /// <summary>
    ///     Gets or initializes the changed parts in the order of <see cref="ShapePart" />.
    /// </summary>
    public IReadOnlyList<PartSettings> Parts { get; init; } = [];

    /// <summary>
    ///     Finds the changes of a part.
    /// </summary>
    /// <param name="part">The part.</param>
    /// <returns>The changes.</returns>
    public PartSettings GetPart(ShapePart part)
    {
        return Parts.FirstOrDefault(settings => settings.Part == part) ?? new PartSettings { Part = part };
    }

    /// <summary>
    ///     Creates a copy with the changes of a part.
    /// </summary>
    /// <param name="part">The changes.</param>
    /// <returns>The copy.</returns>
    public ShapeSettings WithPart(PartSettings part)
    {
        return this with { Parts = [..Parts.Where(settings => settings.Part != part.Part).Append(part).OrderBy(settings => settings.Part)] };
    }

    /// <summary>
    ///     Creates the settings with the defaults of a set and with the defaults of the values that both sets have in common.
    /// </summary>
    /// <param name="colorSet">The set.</param>
    /// <returns>The settings, which contain only the changed colors of the other set.</returns>
    public ShapeSettings Reset(ColorSet colorSet)
    {
        return new ShapeSettings { Parts = [..Parts.Select(part => part.WithColor(colorSet, color: null) with { IsVisible = true }).Where(static part => part is not { LightColor: null, DarkColor: null })] };
    }

    /// <summary>
    ///     Determines whether another style has the same values and the same parts.
    /// </summary>
    /// <param name="other">The other style.</param>
    /// <returns><see langword="true" /> if the styles are equal; otherwise, <see langword="false" />.</returns>
    public bool Equals(ShapeSettings? other)
    {
        return other is not null
               && TransparencyPercent == other.TransparencyPercent
               && ExtrusionMillimeters.Equals(other.ExtrusionMillimeters)
               && DiameterMillimeters.Equals(other.DiameterMillimeters)
               && AxisLengthMillimeters.Equals(other.AxisLengthMillimeters)
               && ScalePercent == other.ScalePercent
               && Parts.SequenceEqual(other.Parts);
    }

    /// <inheritdoc />
    public override int GetHashCode()
    {
        return HashCode.Combine(TransparencyPercent, ExtrusionMillimeters, DiameterMillimeters, AxisLengthMillimeters, ScalePercent, Parts.Count);
    }
}
