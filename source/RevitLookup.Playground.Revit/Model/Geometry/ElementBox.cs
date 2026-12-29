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
///     Represents the box around an element, in meters.
/// </summary>
/// <param name="Minimum">The corner with the smallest coordinates.</param>
/// <param name="Maximum">The corner with the largest coordinates.</param>
internal readonly record struct ElementBox(SpacePoint Minimum, SpacePoint Maximum)
{
    /// <summary>
    ///     Gets the size of the box.
    /// </summary>
    public SpacePoint Size => Maximum - Minimum;

    /// <summary>
    ///     Gets the center of the box.
    /// </summary>
    public SpacePoint Center => (Minimum + Maximum) * 0.5;

    /// <summary>
    ///     Determines whether the box has a common point with another one.
    /// </summary>
    /// <param name="other">The other box.</param>
    /// <returns><see langword="true" /> if the boxes touch or overlap; otherwise, <see langword="false" />.</returns>
    public bool Intersects(ElementBox other)
    {
        return Minimum.X <= other.Maximum.X && other.Minimum.X <= Maximum.X
            && Minimum.Y <= other.Maximum.Y && other.Minimum.Y <= Maximum.Y
            && Minimum.Z <= other.Maximum.Z && other.Minimum.Z <= Maximum.Z;
    }

    /// <summary>
    ///     Creates the box around points.
    /// </summary>
    /// <param name="points">The points.</param>
    /// <returns>The box.</returns>
    public static ElementBox Create(IReadOnlyCollection<SpacePoint> points)
    {
        return new ElementBox(
            new SpacePoint(points.Min(static point => point.X), points.Min(static point => point.Y), points.Min(static point => point.Z)),
            new SpacePoint(points.Max(static point => point.X), points.Max(static point => point.Y), points.Max(static point => point.Z)));
    }
}
