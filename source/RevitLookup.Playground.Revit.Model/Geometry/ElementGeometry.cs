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

namespace RevitLookup.Playground.Revit.Model.Geometry;

/// <summary>
///     Represents the geometry of an element. The box, the location, and the sizes of the element follow from it.
/// </summary>
internal sealed record ElementGeometry
{
    private ElementGeometry(ElementBox box)
    {
        Box = box;
    }

    /// <summary>
    ///     Gets the box around the element.
    /// </summary>
    public ElementBox Box { get; }

    /// <summary>
    ///     Gets the solid, or <see langword="null" /> if the element is a curve.
    /// </summary>
    public SampleSolid? Solid { get; private init; }

    /// <summary>
    ///     Gets or initializes the curve that defines the place of the element, or <see langword="null" /> if the element has none.
    /// </summary>
    public SpaceCurve? Axis { get; init; }

    /// <summary>
    ///     Gets or initializes the point that defines the place of the element, or <see langword="null" /> if the element has none.
    /// </summary>
    public SpacePoint? Position { get; init; }

    /// <summary>
    ///     Gets or initializes the counterclockwise angle of the element in radians, from 0 to 2π.
    /// </summary>
    public double Angle
    {
        get;
        init => field = (value % Math.Tau + Math.Tau) % Math.Tau;
    }

    /// <summary>
    ///     Creates the geometry of an element with a volume.
    /// </summary>
    /// <param name="solid">The solid.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry Create(SampleSolid solid)
    {
        return new ElementGeometry(solid.Box) { Solid = solid };
    }

    /// <summary>
    ///     Creates the geometry of an element that is a curve.
    /// </summary>
    /// <param name="axis">The curve.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry Create(SpaceCurve axis)
    {
        return new ElementGeometry(ElementBox.Create(axis.Points)) { Axis = axis };
    }
}
