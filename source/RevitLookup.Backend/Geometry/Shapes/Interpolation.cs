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

namespace RevitLookup.Backend.Geometry.Shapes;

/// <summary>
///     Calculates the sizes of the arrows and the distances between the parts from the size of a shape, in feet.
/// </summary>
internal static class Interpolation
{
    private const double MinRadius = 0.1 / 12;
    private const double MaxRadius = 3d / 12;
    private const double MinArea = 0.01;
    private const double MaxArea = 1;
    private const double MinOffset = 0.01;
    private const double MaxOffset = 0.1;

    /// <summary>
    ///     Returns the number of the sides of a tube.
    /// </summary>
    /// <param name="radius">The radius of the tube.</param>
    /// <returns>A number from 6 to 33.</returns>
    public static int GetTubeSideCount(double radius)
    {
        return (int)Interpolate(radius, MinRadius, MaxRadius, minResult: 6, maxResult: 33);
    }

    /// <summary>
    ///     Returns the distance from a tube to its arrows.
    /// </summary>
    /// <param name="diameter">The diameter of the tube.</param>
    /// <returns>The distance.</returns>
    public static double GetTubeOffset(double diameter)
    {
        return Interpolate(diameter, MinRadius, MaxRadius, MinOffset, MaxOffset);
    }

    /// <summary>
    ///     Returns the distance from a surface to the arrows of its normals.
    /// </summary>
    /// <param name="area">The area of the surface in square feet.</param>
    /// <returns>The distance.</returns>
    public static double GetNormalOffset(double area)
    {
        return Interpolate(area, MinArea, MaxArea, MinOffset, MaxOffset);
    }

    /// <summary>
    ///     Returns the length of the normal of a surface.
    /// </summary>
    /// <param name="area">The area of the surface in square feet.</param>
    /// <returns>The length.</returns>
    public static double GetNormalLength(double area)
    {
        return Interpolate(area, MinArea, MaxArea, minResult: 0.1, maxResult: 1);
    }

    /// <summary>
    ///     Returns the length of the axes of a box.
    /// </summary>
    /// <param name="box">The box.</param>
    /// <returns>The length.</returns>
    public static double GetAxisLength(BoxModel box)
    {
        var size = box.Max - box.Min;
        var maxSize = Math.Max(size.X, Math.Max(size.Y, size.Z));

        return maxSize > 2 ? 1 : maxSize * 0.35;
    }

    private static double Interpolate(double value, double minValue, double maxValue, double minResult, double maxResult)
    {
        if (value <= minValue)
        {
            return minResult;
        }

        return value >= maxValue ? maxResult : minResult + (value - minValue) / (maxValue - minValue) * (maxResult - minResult);
    }
}
