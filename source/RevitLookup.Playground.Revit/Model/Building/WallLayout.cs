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
///     Places the walls along the facades and along the grids of the two parts of the building.
/// </summary>
internal static class WallLayout
{
    /// <summary>
    ///     The smallest length and height of a wall in meters.
    /// </summary>
    /// <remarks>The International Building Code requires ceilings of 7 feet 6 inches.</remarks>
    private const double MinimumSize = 2.4;

    private const double MinimumThickness = 0.06;

    /// <summary>
    ///     The share of the partitions that follow no grid.
    /// </summary>
    private const float AngledShare = 0.12f;

    private const double Degree = Math.PI / 180;

    private static readonly double[] ArcAngles = [Math.PI / 4, Math.PI / 3, Math.PI / 2];

    /// <summary>
    ///     Returns the thickness of a wall in the plan.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <returns>The thickness in meters. A curtain wall has the thickness of its panels.</returns>
    public static double GetThickness(SampleWall wall)
    {
        return Math.Max(wall.WidthMillimeters / 1000, MinimumThickness);
    }

    /// <summary>
    ///     Selects the length of a straight wall.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <returns>The length in meters.</returns>
    public static double GetLength(SampleWall wall)
    {
        var minimum = wall.Construction.Kind is ConstructionKind.Curtain ? 2 * BuildingLayout.Bay : MinimumSize;
        var maximum = wall.IsExterior ? 3 * BuildingLayout.Bay : 2 * BuildingLayout.Bay;

        return wall.CreateRandom("Length").Length(minimum, maximum);
    }

    /// <summary>
    ///     Creates the geometry of a wall.
    /// </summary>
    /// <param name="wall">The wall.</param>
    /// <param name="random">The generator of the wall.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry Create(SampleWall wall, Randomizer random)
    {
        var part = BuildingPart.Select(random);
        var length = GetLength(wall);
        var side = random.Int(0, 3);
        if (length > (side % 2 == 0 ? part.Width : part.Depth))
        {
            // The next side is longer
            side = (side + 1) % 4;
        }

        // A horizontal section of an inclined wall is wider than the wall
        var thickness = GetThickness(wall) / Math.Cos(wall.SlantAngle);
        var height = wall.TopMeters - wall.BaseMeters;

        // An arc turns its exterior side with it, and an inclined partition stands inside the building
        var tilt = !wall.IsExterior && !wall.IsArc && random.Bool(AngledShare) ? random.Int(1, 17) * 5 * Degree : 0;
        var rotation = new PlanMotion(side * PlanMotion.QuarterTurn + tilt, 0, 0);
        var (region, axis) = wall.IsArc ? CreateArc(random, thickness) : CreateLine(length, thickness);

        var frame = SolidFrame.CreateHorizontal(wall.BaseMeters);
        var size = new SampleSolid(region.Move(rotation), frame, height).Box;
        var corner = wall.IsExterior ? GetFacadeCorner(part, size, side, thickness, random)
            : tilt > 0 ? GetFreeCorner(part, size, random)
            : GetPartitionCorner(part, size, side, random);
        var motion = (rotation with { X = corner.X - size.Minimum.X, Y = corner.Y - size.Minimum.Y }).Then(part.Motion);

        return CreateGeometry(wall, region, axis, thickness, height, motion);
    }

    /// <summary>
    ///     Creates the geometry of a member of a stacked wall. It has the location line of the stacked wall.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <param name="owner">The stacked wall.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry CreateMember(SampleWall member, SampleWall owner)
    {
        var ownerAxis = owner.Geometry!.Axis!;
        var corner = owner.IsOriginallyFlipped ? ownerAxis.Start : ownerAxis.End;
        var thickness = GetThickness(member);
        var (region, axis) = CreateLine(ownerAxis.Length, thickness);
        var motion = new PlanMotion(0, 0, -thickness / 2).Then(new PlanMotion(owner.Geometry.Angle, corner.X, corner.Y));

        return CreateGeometry(member, region, axis, thickness, member.TopMeters - member.BaseMeters, motion);
    }

    private static ElementGeometry CreateGeometry(SampleWall wall, PlanRegion region, PlanCurve axis, double thickness, double height, PlanMotion motion)
    {
        // Revit draws the exterior side of a wall at the left side of its location line, and a flip exchanges the sides
        var direction = wall.IsOriginallyFlipped ? axis : axis.Reverse();
        var frame = SolidFrame.CreateHorizontal(wall.BaseMeters);
        var (start, end) = wall.IsOriginallyFlipped ? ("Start", "End") : ("End", "Start");
        var solid = wall.SlantAngle == 0
            ? new SampleSolid(region.Move(motion), frame, height) { SideNames = ["Exterior", end, "Interior", start] }
            : CreateSlantedSolid(axis.Length, thickness, height, wall, motion) with { SideNames = ["Exterior", "Bottom", "Interior", "Top"], EndNames = (start, end) };

        return ElementGeometry.Create(solid) with { Axis = frame.Place(direction.Move(motion)), Angle = motion.Angle };
    }

    /// <summary>
    ///     Creates a solid with an inclined section.
    /// </summary>
    private static SampleSolid CreateSlantedSolid(double length, double width, double height, SampleWall wall, PlanMotion motion)
    {
        var shift = height * Math.Tan(wall.SlantAngle);
        var section = PlanRegion.CreatePolygon(new PlanPoint(shift, height), new PlanPoint(0, 0), new PlanPoint(width, 0), new PlanPoint(width + shift, height));
        var origin = motion.Apply(new PlanPoint(0, 0));
        var inside = (motion with { Angle = motion.Angle + PlanMotion.QuarterTurn }).Direction;

        return new SampleSolid(section, new SolidFrame(new SpacePoint(origin.X, origin.Y, wall.BaseMeters), new SpacePoint(inside.X, inside.Y, 0), new SpacePoint(0, 0, 1)), length);
    }

    private static (PlanRegion Region, PlanCurve Axis) CreateLine(double length, double thickness)
    {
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

    private static PlanPoint GetFacadeCorner(BuildingPart part, ElementBox size, int side, double thickness, Randomizer random)
    {
        var corner = GetFreeCorner(part, size, random);

        // The inner side of an arc touches the building
        return side switch
        {
            0 => corner with { Y = thickness - size.Size.Y },
            1 => corner with { X = part.Width },
            2 => corner with { Y = part.Depth },
            _ => corner with { X = thickness - size.Size.X }
        };
    }

    private static PlanPoint GetPartitionCorner(BuildingPart part, ElementBox size, int side, Randomizer random)
    {
        const int rowPitch = 4;
        const int columnPitch = 3;

        return side % 2 == 0
            ? GetFreeCorner(part, size, random) with { Y = rowPitch * random.Int(1, (int)(part.Depth / rowPitch) - 1) }
            : new PlanPoint(columnPitch * random.Int(1, (int)(part.Width / columnPitch) - 1), random.Bool() ? 0 : part.Depth - size.Size.Y);
    }

    private static PlanPoint GetFreeCorner(BuildingPart part, ElementBox size, Randomizer random)
    {
        return new PlanPoint(BuildingLayout.Snap(random.Double() * (part.Width - size.Size.X)), BuildingLayout.Snap(random.Double() * (part.Depth - size.Size.Y)));
    }
}
