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

using RevitLookup.Contracts.Geometry;

namespace RevitLookup.Backend.Geometry.Shapes;

/// <summary>
///     Represents the triangles or the lines of a shape that have one color.
/// </summary>
/// <param name="part">The part of the shape that shows or hides the layer.</param>
/// <param name="isSurface"><see langword="true" /> if the layer consists of triangles; <see langword="false" /> if it consists of lines.</param>
/// <param name="createGeometry">The function that calculates the vertices.</param>
internal sealed class ShapeLayer(ShapePart part, bool isSurface, Func<LayerGeometry> createGeometry)
{
    /// <summary>
    ///     Gets the part of the shape that shows or hides the layer.
    /// </summary>
    public ShapePart Part { get; } = part;

    /// <summary>
    ///     Gets or initializes the part whose color the layer has.
    /// </summary>
    /// <value>Defaults to <see cref="Part" />.</value>
    /// <remarks>A layer with the color of another part is visible only together with this part.</remarks>
    public ShapePart ColorPart { get; init; } = part;

    /// <summary>
    ///     Gets a value indicating whether the layer consists of triangles.
    /// </summary>
    /// <remarks>Only triangles can be transparent.</remarks>
    public bool IsSurface => isSurface;

    /// <summary>
    ///     Gets the number of the vertices of one triangle or one line.
    /// </summary>
    public int PrimitiveSize => isSurface ? 3 : 2;

    /// <summary>
    ///     Calculates the vertices.
    /// </summary>
    /// <returns>The triangles or the lines.</returns>
    /// <remarks>Any thread can call the method. The layer doesn't store the result.</remarks>
    public LayerGeometry CreateGeometry()
    {
        return createGeometry.Invoke();
    }
}
