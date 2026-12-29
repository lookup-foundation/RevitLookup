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

using RevitLookup.Playground.Revit.Model.Units;

namespace RevitLookup.Playground.Revit.Model.Geometry;

/// <summary>
///     Converts the geometry of the building to the Revit API.
/// </summary>
internal static class SampleGeometry
{
    /// <summary>
    ///     The distance between two points that Revit accepts as the same, in feet.
    /// </summary>
    public const double Tolerance = 1e-9;

    private const int CoordinateDigits = 10;
    private const double MillimetersInMeter = 1000;

    /// <summary>
    ///     Converts a length.
    /// </summary>
    /// <param name="meters">The length in meters.</param>
    /// <returns>The length in feet.</returns>
    public static double ToFeet(double meters)
    {
        return SampleQuantity.FromMillimeters(meters * MillimetersInMeter).InternalValue;
    }

    /// <summary>
    ///     Converts an area.
    /// </summary>
    /// <param name="squareMeters">The area in square meters.</param>
    /// <returns>The area in square feet.</returns>
    public static double ToSquareFeet(double squareMeters)
    {
        return SampleQuantity.FromSquareMeters(squareMeters).InternalValue;
    }

    /// <summary>
    ///     Converts a volume.
    /// </summary>
    /// <param name="cubicMeters">The volume in cubic meters.</param>
    /// <returns>The volume in cubic feet.</returns>
    public static double ToCubicFeet(double cubicMeters)
    {
        return SampleQuantity.FromCubicMeters(cubicMeters).InternalValue;
    }

    /// <summary>
    ///     Converts a point.
    /// </summary>
    /// <param name="point">The point in meters.</param>
    /// <returns>The point in feet.</returns>
    public static XYZ CreatePoint(SpacePoint point)
    {
        return new XYZ(ToFeet(Round(point.X)), ToFeet(Round(point.Y)), ToFeet(Round(point.Z)));
    }

    /// <summary>
    ///     Converts a direction.
    /// </summary>
    /// <param name="direction">The vector with the length 1.</param>
    /// <returns>The same vector.</returns>
    public static XYZ CreateDirection(SpacePoint direction)
    {
        return new XYZ(Round(direction.X), Round(direction.Y), Round(direction.Z));
    }

    /// <summary>
    ///     Converts a point of the Revit API to a point of the plan.
    /// </summary>
    /// <param name="point">The point in feet.</param>
    /// <returns>The point in meters.</returns>
    public static PlanPoint ToPlanPoint(XYZ point)
    {
        return new PlanPoint(SampleUnit.Millimeters.FromInternal(point.X) / MillimetersInMeter, SampleUnit.Millimeters.FromInternal(point.Y) / MillimetersInMeter);
    }

    /// <summary>
    ///     Removes the errors of the calculations from a number.
    /// </summary>
    /// <param name="value">The number.</param>
    /// <returns>The number with 10 digits after the point.</returns>
    /// <remarks>The sum with zero converts -0 to 0, because the text of a point contains the sign.</remarks>
    public static double Round(double value)
    {
        return Math.Round(value, CoordinateDigits) + 0.0;
    }
}
