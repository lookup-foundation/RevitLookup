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
///     Represents the sizes that change the vertices of a drawing, in feet.
/// </summary>
/// <param name="Extrusion">The distance between a face or a mesh and its drawing.</param>
/// <param name="Diameter">The diameter of the tube around a curve.</param>
/// <param name="AxisLength">The length of an axis from a point to its arrow.</param>
/// <param name="Scale">The size of the drawing of a solid relative to the solid.</param>
public readonly record struct ShapeSizes(double Extrusion, double Diameter, double AxisLength, double Scale)
{
    /// <summary>
    ///     The number of the millimeters in a foot, the unit of a length in the Revit API.
    /// </summary>
    public const double MillimetersInFoot = 304.8;

    private const double DefaultDiameterMillimeters = 50;
    private const double DefaultAxisLengthMillimeters = 150;
    private const int DefaultScalePercent = 100;

    /// <summary>
    ///     Reads the sizes from the style of a shape.
    /// </summary>
    /// <param name="style">The style.</param>
    /// <returns>The sizes. A size that the style doesn't contain has its default.</returns>
    public static ShapeSizes FromStyle(ShapeStyle style)
    {
        return new ShapeSizes(
            (style.ExtrusionMillimeters ?? 0) / MillimetersInFoot,
            (style.DiameterMillimeters ?? DefaultDiameterMillimeters) / MillimetersInFoot,
            (style.AxisLengthMillimeters ?? DefaultAxisLengthMillimeters) / MillimetersInFoot,
            (style.ScalePercent ?? DefaultScalePercent) / 100d);
    }
}
