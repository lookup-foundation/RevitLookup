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

namespace RevitLookup.Playground.Model.Geometry;

/// <summary>
///     Represents the place of a section in the coordinates of the building.
/// </summary>
/// <param name="Origin">The origin of the section.</param>
/// <param name="XAxis">The direction of the X axis of the section.</param>
/// <param name="YAxis">The direction of the Y axis of the section.</param>
internal sealed record SolidFrame(SpacePoint Origin, SpacePoint XAxis, SpacePoint YAxis)
{
    /// <summary>
    ///     Gets the direction in which a solid extends from its section.
    /// </summary>
    public SpacePoint Direction { get; } = XAxis.Cross(YAxis);

    /// <summary>
    ///     Creates the place of a plan, from which a solid extends upwards.
    /// </summary>
    /// <param name="elevation">The height of the plan above the ground.</param>
    /// <returns>The place.</returns>
    public static SolidFrame CreateHorizontal(double elevation)
    {
        return new SolidFrame(new SpacePoint(0, 0, elevation), new SpacePoint(1, 0, 0), new SpacePoint(0, 1, 0));
    }

    /// <summary>
    ///     Creates the place of a vertical section, from which a solid extends along or across the building.
    /// </summary>
    /// <param name="origin">The origin of the section.</param>
    /// <param name="isAlongBuilding"><see langword="true" /> for a solid along the X axis; <see langword="false" /> for a solid along the Y axis.</param>
    /// <returns>The place.</returns>
    public static SolidFrame CreateVertical(SpacePoint origin, bool isAlongBuilding)
    {
        return new SolidFrame(origin, isAlongBuilding ? new SpacePoint(0, 1, 0) : new SpacePoint(-1, 0, 0), new SpacePoint(0, 0, 1));
    }

    /// <summary>
    ///     Places a point of the section.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <param name="distance">The distance from the section.</param>
    /// <returns>The point in the coordinates of the building.</returns>
    public SpacePoint Place(PlanPoint point, double distance = 0)
    {
        return Origin + XAxis * point.X + YAxis * point.Y + Direction * distance;
    }

    /// <summary>
    ///     Places a curve of the section.
    /// </summary>
    /// <param name="curve">The curve.</param>
    /// <param name="distance">The distance from the section.</param>
    /// <returns>The curve in the coordinates of the building.</returns>
    public SpaceCurve Place(PlanCurve curve, double distance = 0)
    {
        return new SpaceCurve([.. curve.Points.Select(point => Place(point, distance))], curve.Length)
        {
            Circle = curve is PlanArc arc ? new SpaceCircle(Place(arc.Center, distance), Direction * Math.Sign(arc.SweepAngle), arc.Radius) : null
        };
    }
}
