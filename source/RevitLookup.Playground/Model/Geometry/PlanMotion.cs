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
///     Represents a rotation around the origin of a plan and the shift that follows it.
/// </summary>
/// <param name="QuarterTurns">The number of the counterclockwise turns by 90 degrees, from 0 to 3.</param>
/// <param name="X">The shift along the X axis in meters.</param>
/// <param name="Y">The shift along the Y axis in meters.</param>
internal readonly record struct PlanMotion(int QuarterTurns, double X, double Y)
{
    /// <summary>
    ///     Gets the angle of the rotation in radians.
    /// </summary>
    public double Angle => QuarterTurns * Math.PI / 2;

    /// <summary>
    ///     Moves a point.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <returns>The moved point.</returns>
    public PlanPoint Apply(PlanPoint point)
    {
        var (x, y) = QuarterTurns switch
        {
            0 => (point.X, point.Y),
            1 => (-point.Y, point.X),
            2 => (-point.X, -point.Y),
            _ => (point.Y, -point.X)
        };

        return new PlanPoint(x + X, y + Y);
    }
}
