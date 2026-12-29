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
///     Represents a point or a direction in the coordinates of the building, in meters.
/// </summary>
/// <param name="X">The coordinate along the building.</param>
/// <param name="Y">The coordinate across the building.</param>
/// <param name="Z">The height above the ground.</param>
internal readonly record struct SpacePoint(double X, double Y, double Z)
{
    /// <summary>
    ///     Adds the coordinates of two points.
    /// </summary>
    /// <param name="left">The first point.</param>
    /// <param name="right">The second point.</param>
    /// <returns>The sum.</returns>
    public static SpacePoint operator +(SpacePoint left, SpacePoint right)
    {
        return new SpacePoint(left.X + right.X, left.Y + right.Y, left.Z + right.Z);
    }

    /// <summary>
    ///     Subtracts the coordinates of two points.
    /// </summary>
    /// <param name="left">The first point.</param>
    /// <param name="right">The second point.</param>
    /// <returns>The difference.</returns>
    public static SpacePoint operator -(SpacePoint left, SpacePoint right)
    {
        return left + right * -1;
    }

    /// <summary>
    ///     Multiplies the coordinates of a point.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <param name="factor">The factor.</param>
    /// <returns>The product.</returns>
    public static SpacePoint operator *(SpacePoint point, double factor)
    {
        return new SpacePoint(point.X * factor, point.Y * factor, point.Z * factor);
    }

    /// <summary>
    ///     Computes the direction that is perpendicular to two directions.
    /// </summary>
    /// <param name="other">The second direction.</param>
    /// <returns>The cross product.</returns>
    public SpacePoint Cross(SpacePoint other)
    {
        return new SpacePoint(Y * other.Z - Z * other.Y, Z * other.X - X * other.Z, X * other.Y - Y * other.X);
    }

    /// <summary>
    ///     Converts a difference of two points to a direction.
    /// </summary>
    /// <returns>The direction with the length 1.</returns>
    public SpacePoint Normalize()
    {
        return this * (1 / Math.Sqrt(X * X + Y * Y + Z * Z));
    }
}
