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

using Bogus;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Building;

/// <summary>
///     Places the ducts above the corridor.
/// </summary>
internal static class DuctLayout
{
    /// <summary>
    ///     The name of the duct type with a circular section.
    /// </summary>
    public const string RoundType = "Round Duct - Taps";

    /// <summary>
    ///     The heights of the axis above the level. The highest duct of 400 mm ends below the beams.
    /// </summary>
    private const double MinimumAxisHeight = 2.9;

    private const double MaximumAxisHeight = 3.3;
    private const double MinimumLength = 1;

    /// <summary>
    ///     The preferred <see href="https://www.engineeringtoolbox.com/rectangular-ducts-d_1010.html">sizes of rectangular ducts</see> up to 800 mm.
    /// </summary>
    private static readonly (double Width, double Height)[] Sizes = [(0.2, 0.1), (0.3, 0.15), (0.3, 0.2), (0.4, 0.2), (0.4, 0.3), (0.5, 0.3), (0.6, 0.3), (0.6, 0.4), (0.8, 0.4)];

    /// <summary>
    ///     The recommended diameters of EN 1506 up to 500 mm.
    /// </summary>
    private static readonly double[] Diameters = [0.1, 0.125, 0.16, 0.2, 0.25, 0.315, 0.4, 0.5];

    /// <summary>
    ///     Creates the geometry of a duct.
    /// </summary>
    /// <param name="duct">The duct.</param>
    /// <param name="random">The generator of the duct.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry Create(SampleElement duct, Randomizer random)
    {
        var isAlongBuilding = random.Bool(0.6f);
        var angle = isAlongBuilding ? 0 : PlanTransform.RightAngle;
        var length = random.Length(MinimumLength, 2 * BuildingLayout.Bay);
        var size = random.ArrayElement(Sizes);
        var section = duct.Name == RoundType
            ? PlanRegion.CreateCircle(random.ArrayElement(Diameters))
            : PlanRegion.CreateRectangle(size.Width, size.Height).Move(new PlanTransform(0, -size.Width / 2, -size.Height / 2));

        var x = random.Length(MinimumLength, BuildingLayout.Width - (isAlongBuilding ? length : 0) - MinimumLength);
        var y = random.Length(MinimumLength, BuildingLayout.Depth - (isAlongBuilding ? 0 : length) - MinimumLength);
        var start = new SpacePoint(x, y, duct.Level!.ElevationMeters + random.Length(MinimumAxisHeight, MaximumAxisHeight));
        var frame = SolidFrame.CreateVertical(start, angle);

        return ElementGeometry.Create(new SampleSolid(section, frame, length)) with
        {
            Axis = SpaceCurve.CreateLine(start, start + frame.Direction * length, length),
            Angle = angle
        };
    }
}
