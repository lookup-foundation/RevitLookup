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
    ///     Creates the same curve in the opposite direction.
    /// </summary>
    /// <returns>The curve.</returns>
    public SpaceCurve Reverse()
    {
        return this with { Points = [.. Points.Reverse()], Circle = Circle?.Reverse() };
    }
}

/// <summary>
///     Represents the circle of an arc.
/// </summary>
/// <param name="Center">The center.</param>
/// <param name="Normal">The direction from which the arc is counterclockwise.</param>
internal sealed record SpaceCircle(SpacePoint Center, SpacePoint Normal)
{
    /// <summary>
    ///     Creates the same circle with the opposite direction.
    /// </summary>
    /// <returns>The circle.</returns>
    public SpaceCircle Reverse()
    {
        return this with { Normal = Normal * -1 };
    }
}
