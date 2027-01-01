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
using RevitLookup.Playground.Revit.Model.Constructions;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Building;

/// <summary>
///     Places the floors within the building.
/// </summary>
internal static class FloorLayout
{
    /// <summary>
    ///     The distance from the opening of a stair to the edge of the floor in meters.
    /// </summary>
    private const double OpeningMargin = 0.5;

    /// <summary>
    ///     Returns the thickness of a floor type.
    /// </summary>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The thickness in meters.</returns>
    public static double GetThickness(string typeName)
    {
        return FloorConstructions.Find(typeName)!.WidthMillimeters / 1000;
    }

    /// <summary>
    ///     Creates the geometry of a floor.
    /// </summary>
    /// <param name="floor">The floor.</param>
    /// <param name="random">The generator of the floor.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry Create(SampleElement floor, Randomizer random)
    {
        const double minimumSize = 2 * BuildingLayout.Bay;

        var shape = random.Enum<PlanShape>();
        var depth = random.Length(minimumSize, BuildingLayout.Depth);
        var width = random.Length(shape is PlanShape.Rounded ? depth / 2 + minimumSize : minimumSize, BuildingLayout.Width);
        var outline = PlanOutline.Create(shape, width, depth, BuildingLayout.Bay, random);
        var region = random.Bool() ? CutStair(outline, random) : outline.Region;

        var corner = new PlanPoint(random.Length(0, BuildingLayout.Width - width), random.Length(0, BuildingLayout.Depth - depth));
        var transform = random.Bool() ? new PlanTransform(Math.PI, corner.X + width, corner.Y + depth) : new PlanTransform(0, corner.X, corner.Y);
        var thickness = GetThickness(floor.Name);

        return ElementGeometry.Create(new SampleSolid(region.Move(transform), SolidFrame.CreateHorizontal(floor.Level!.ElevationMeters - thickness), thickness));
    }

    /// <summary>
    ///     Cuts the opening of a stair with two flights.
    /// </summary>
    /// <remarks>
    ///     The International Building Code requires flights and landings of 44 inches, risers up to 7 inches, and treads of 11 inches.
    ///     A storey of 4 m has 23 risers, and each flight has 11 treads.
    /// </remarks>
    private static PlanRegion CutStair(PlanOutline outline, Randomizer random)
    {
        var length = random.Length(5.4, 6);
        var width = random.Length(2.4, 3);
        var corner = new PlanPoint(random.Length(OpeningMargin, outline.BaseWidth - length - OpeningMargin), random.Length(OpeningMargin, outline.BaseDepth - width - OpeningMargin));

        return outline.Region.Cut(corner, length, width);
    }
}
