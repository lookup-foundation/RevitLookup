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
///     Represents a rotation around the origin of a plan and the shift that follows it.
/// </summary>
/// <param name="Angle">The counterclockwise angle of the rotation in radians.</param>
/// <param name="X">The shift along the X axis in meters.</param>
/// <param name="Y">The shift along the Y axis in meters.</param>
public readonly record struct PlanTransform(double Angle, double X, double Y)
{
    /// <summary>
    ///     The angle of 90 degrees in radians.
    /// </summary>
    public const double RightAngle = Math.PI / 2;

    /// <summary>
    ///     The number of the digits after the point of a sine and a cosine. A turn by 90 degrees moves the points without a remainder.
    /// </summary>
    private const int DirectionDigits = 15;

    /// <summary>
    ///     Gets the direction of the X axis after the rotation.
    /// </summary>
    public PlanPoint Direction => new(Math.Round(Math.Cos(Angle), DirectionDigits), Math.Round(Math.Sin(Angle), DirectionDigits));

    /// <summary>
    ///     Moves a point.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <returns>The moved point.</returns>
    public PlanPoint Apply(PlanPoint point)
    {
        var direction = Direction;

        return new PlanPoint(direction.X * point.X - direction.Y * point.Y + X, direction.Y * point.X + direction.X * point.Y + Y);
    }

    /// <summary>
    ///     Combines the transformation with the next one.
    /// </summary>
    /// <param name="next">The transformation that follows this one.</param>
    /// <returns>The transformation with the result of both.</returns>
    public PlanTransform Then(PlanTransform next)
    {
        var shift = next.Apply(new PlanPoint(X, Y));

        return new PlanTransform(Angle + next.Angle, shift.X, shift.Y);
    }
}
