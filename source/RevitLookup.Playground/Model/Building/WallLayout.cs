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
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Model.Geometry;

namespace RevitLookup.Playground.Model.Building;

/// <summary>
///     Places the walls along the facade and along the grid.
/// </summary>
internal static class WallLayout
{
    /// <summary>
    ///     The smallest length and height of a wall in meters.
    /// </summary>
    /// <remarks>The International Building Code requires ceilings of 7 feet 6 inches.</remarks>
    private const double MinimumSize = 2.4;

    private const double MinimumThickness = 0.06;

    private static readonly double[] ArcAngles = [Math.PI / 4, Math.PI / 3, Math.PI / 2];

    /// <summary>
    ///     Determines whether a wall is an arc in the plan.
    /// </summary>
    /// <param name="index">The index of the wall.</param>
    /// <returns><see langword="true" /> for every eighth wall; otherwise, <see langword="false" />.</returns>
    public static bool IsArc(int index)
    {
        return index % 8 == 5;
    }

    /// <summary>
    ///     Creates the geometry of a wall.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <param name="random">The generator of the wall.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry Create(SampleWall wall, Randomizer random)
    {
        var side = wall.Index % 4;
        var thickness = Math.Max(wall.WidthMillimeters / 1000, MinimumThickness);
        var height = random.Length(MinimumSize, BuildingLayout.StoreyHeight);
        var (region, axis) = IsArc(wall.Index) ? CreateArc(random, thickness) : CreateLine(random, wall, thickness);

        // The exterior side of the section looks against the Y axis
        var rotation = new PlanMotion(side, 0, 0);
        var frame = SolidFrame.CreateHorizontal(wall.Level!.ElevationMeters);
        var size = new SampleSolid(region.Move(rotation), frame, height).Box;
        var corner = wall.IsExterior ? GetFacadeCorner(size, side, thickness, random) : GetPartitionCorner(size, wall.Index, random);
        var motion = rotation with { X = corner.X - size.Minimum.X, Y = corner.Y - size.Minimum.Y };

        return ElementGeometry.Create(new SampleSolid(region.Move(motion), frame, height) { SideNames = ["Exterior", "End", "Interior", "Start"] }) with
        {
            Axis = frame.Place(axis.Move(motion)),
            QuarterTurns = side
        };
    }

    private static (PlanRegion Region, PlanCurve Axis) CreateLine(Randomizer random, SampleWall wall, double thickness)
    {
        var maximumLength = wall.IsExterior ? 3 * BuildingLayout.Bay : wall.Index % 2 == 0 ? 2 * BuildingLayout.Bay : 8;
        var length = random.Length(MinimumSize, maximumLength);

        return (PlanRegion.CreateRectangle(length, thickness), new PlanLine(new PlanPoint(0, thickness / 2), new PlanPoint(length, thickness / 2)));
    }

    private static (PlanRegion Region, PlanCurve Axis) CreateArc(Randomizer random, double thickness)
    {
        var angle = random.ArrayElement(ArcAngles);
        var radius = random.Length(BuildingLayout.Bay / 2, BuildingLayout.Bay);
        var axis = new PlanArc(new PlanPoint(0, 0), radius, -(Math.PI + angle) / 2, angle);
        var exterior = axis with { Radius = radius + thickness / 2 };
        var interior = new PlanArc(axis.Center, radius - thickness / 2, axis.StartAngle + angle, -angle);

        return (new PlanRegion([exterior, new PlanLine(exterior.Points[^1], interior.Start), interior, new PlanLine(interior.Points[^1], exterior.Start)]), axis);
    }

    private static PlanPoint GetFacadeCorner(ElementBox size, int side, double thickness, Randomizer random)
    {
        var x = BuildingLayout.Snap(random.Double() * (BuildingLayout.Width - size.Size.X));
        var y = BuildingLayout.Snap(random.Double() * (BuildingLayout.Depth - size.Size.Y));

        // The inner side of an arc touches the building
        return side switch
        {
            0 => new PlanPoint(x, thickness - size.Size.Y),
            1 => new PlanPoint(BuildingLayout.Width, y),
            2 => new PlanPoint(x, BuildingLayout.Depth),
            _ => new PlanPoint(thickness - size.Size.X, y)
        };
    }

    private static PlanPoint GetPartitionCorner(ElementBox size, int index, Randomizer random)
    {
        return index % 2 == 0
            ? new PlanPoint(BuildingLayout.Snap(random.Double() * (BuildingLayout.Width - size.Size.X)), (index / 4 % 5 + 1) * 4)
            : new PlanPoint(3 * (1 + index / 4 % 13), index / 52 % 2 == 0 ? 0 : BuildingLayout.Depth - size.Size.Y);
    }
}
