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

namespace RevitLookup.Contracts.Geometry;

/// <summary>
///     Represents the style of a shape.
/// </summary>
/// <remarks>A shape uses only the size of its kind. A size that is <see langword="null" /> has its default.</remarks>
public sealed record ShapeStyle
{
    /// <summary>
    ///     Gets or initializes the color in the form <c>#RRGGBB</c>.
    /// </summary>
    public required string Color { get; init; }

    /// <summary>
    ///     Gets or initializes the transparency of the surfaces from 0 to 100.
    /// </summary>
    public required int TransparencyPercent { get; init; }

    /// <summary>
    ///     Gets or initializes the parts with a separate color and the hidden parts.
    /// </summary>
    /// <remarks>A part that the list doesn't contain is visible and has <see cref="Color" />.</remarks>
    public IReadOnlyList<ShapePartStyle>? Parts { get; init; }

    /// <summary>
    ///     Gets or initializes the distance between a face or a mesh and its drawing.
    /// </summary>
    /// <value>Defaults to 0.</value>
    public double? ExtrusionMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the diameter of the tube around a curve or a chain of curves.
    /// </summary>
    /// <value>Defaults to 50.</value>
    public double? DiameterMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the length of an axis from a point to its arrow.
    /// </summary>
    /// <value>Defaults to 150.</value>
    public double? AxisLengthMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the size of the drawing of a solid relative to the solid.
    /// </summary>
    /// <value>Defaults to 100.</value>
    public int? ScalePercent { get; init; }
}
