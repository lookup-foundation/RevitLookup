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
///     Represents a line or an arc in the coordinates of the building.
/// </summary>
/// <param name="Points">The points from the start to the end, two for a line.</param>
/// <param name="Length">The length in meters.</param>
internal sealed record SpaceCurve(IReadOnlyList<SpacePoint> Points, double Length)
{
    /// <summary>
    ///     Gets the start of the curve.
    /// </summary>
    public SpacePoint Start => Points[0];

    /// <summary>
    ///     Gets the end of the curve.
    /// </summary>
    public SpacePoint End => Points[^1];

    /// <summary>
    ///     Gets or initializes the circle of an arc, or <see langword="null" /> for a line.
    /// </summary>
    public SpaceCircle? Circle { get; init; }

    /// <summary>
    ///     Creates a line.
    /// </summary>
    /// <param name="start">The start of the line.</param>
    /// <param name="end">The end of the line.</param>
    /// <param name="length">The length in meters.</param>
    /// <returns>The curve.</returns>
    public static SpaceCurve CreateLine(SpacePoint start, SpacePoint end, double length)
    {
        return new SpaceCurve([start, end], length);
    }

    /// <summary>
    ///     Computes the distance from the start of a line to the projection of a point.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <returns>The distance in meters.</returns>
    public double GetDistance(SpacePoint point)
    {
        var direction = (End - Start).Normalize();
        var difference = point - Start;

        return difference.X * direction.X + difference.Y * direction.Y + difference.Z * direction.Z;
    }

    /// <summary>
    ///     Creates the same curve in the opposite direction.
    /// </summary>
    /// <returns>The curve.</returns>
    public SpaceCurve Reverse()
    {
        return this with { Points = [.. Points.Reverse()], Circle = Circle is { } circle ? circle with { Normal = circle.Normal * -1 } : null };
    }
}

/// <summary>
///     Represents the circle of an arc.
/// </summary>
/// <param name="Center">The center.</param>
/// <param name="Normal">The direction from which the arc is counterclockwise.</param>
/// <param name="Radius">The radius in meters.</param>
internal sealed record SpaceCircle(SpacePoint Center, SpacePoint Normal, double Radius);
