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
///     Places the columns and the beams on the grid.
/// </summary>
internal static class StructureLayout
{
    private const double MetersInInch = 0.0254;
    private const double SlabThickness = 0.2;

    /// <summary>
    ///     Creates the section of a type.
    /// </summary>
    /// <param name="typeName">The name of the type.</param>
    /// <returns>The section with its center at the origin.</returns>
    /// <remarks>The <see href="https://www.aisc.org/publications/steel-construction-manual-resources/16th-ed-steel-construction-manual/aisc-shapes-database-v16.0/">shapes database</see> of AISC defines the sizes of the steel sections in inches.</remarks>
    public static PlanRegion CreateSection(string typeName)
    {
        return typeName switch
        {
            "Concrete Rectangular 450 x 600" => CreateCenteredRectangle(0.45, 0.6),
            "Concrete Round 600" => PlanRegion.CreateCircle(0.6),
            "W Shapes W10X49" => CreateWideFlange(10, 10, 0.34, 0.56),
            "W Shapes W12X26" => CreateWideFlange(6.49, 12.2, 0.23, 0.38),
            "Concrete Beam 300 x 600" => CreateCenteredRectangle(0.3, 0.6),
            "HSS 6X6X.500" => CreateSquareTube(6, 0.465),
            _ => throw new ArgumentOutOfRangeException(nameof(typeName), typeName, message: null)
        };
    }

    /// <summary>
    ///     Creates the geometry of a column on an intersection of the grid.
    /// </summary>
    /// <param name="column">The column.</param>
    /// <param name="random">The generator of the column.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry CreateColumn(SampleElement column, Randomizer random)
    {
        var motion = new PlanMotion(random.Int(0, 1), BuildingLayout.Bay * (column.Index % 8), BuildingLayout.Bay * (column.Index / 8 % 5));
        var frame = SolidFrame.CreateHorizontal(column.Level!.ElevationMeters);

        return ElementGeometry.Create(new SampleSolid(CreateSection(column.Name).Move(motion), frame, BuildingLayout.StoreyHeight)) with
        {
            Position = frame.Place(new PlanPoint(motion.X, motion.Y)),
            QuarterTurns = motion.QuarterTurns
        };
    }

    /// <summary>
    ///     Creates the geometry of a beam that extends over one or two bays below the slab.
    /// </summary>
    /// <param name="beam">The beam.</param>
    /// <param name="random">The generator of the beam.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry CreateBeam(SampleElement beam, Randomizer random)
    {
        var isAlongBuilding = beam.Index % 2 == 0;
        var bayCount = isAlongBuilding ? 7 : 4;
        var bay = isAlongBuilding ? beam.Index / 2 % bayCount : beam.Index / 16 % bayCount;
        var line = isAlongBuilding ? beam.Index / 14 % 5 : beam.Index / 2 % 8;
        var length = BuildingLayout.Bay * random.Int(1, Math.Min(2, bayCount - bay));

        var section = CreateSection(beam.Name);
        var top = beam.Level!.ElevationMeters + BuildingLayout.StoreyHeight - SlabThickness;
        var start = isAlongBuilding ? new SpacePoint(BuildingLayout.Bay * bay, BuildingLayout.Bay * line, top) : new SpacePoint(BuildingLayout.Bay * line, BuildingLayout.Bay * bay, top);
        var frame = SolidFrame.CreateVertical(start, isAlongBuilding);
        var height = section.Outline.Max(static curve => curve.Start.Y);

        return ElementGeometry.Create(new SampleSolid(section.Move(new PlanMotion(0, 0, -height)), frame, length)) with
        {
            Axis = SpaceCurve.CreateLine(start, start + frame.Direction * length, length),
            QuarterTurns = isAlongBuilding ? 0 : 1
        };
    }

    private static PlanRegion CreateCenteredRectangle(double width, double height)
    {
        return PlanRegion.CreateRectangle(width, height).Move(new PlanMotion(0, -width / 2, -height / 2));
    }

    private static PlanRegion CreateWideFlange(double flangeWidth, double height, double webThickness, double flangeThickness)
    {
        var side = flangeWidth * MetersInInch / 2;
        var top = height * MetersInInch / 2;
        var web = webThickness * MetersInInch / 2;
        var flange = top - flangeThickness * MetersInInch;

        return PlanRegion.CreatePolygon(
            new PlanPoint(-side, -top),
            new PlanPoint(side, -top),
            new PlanPoint(side, -flange),
            new PlanPoint(web, -flange),
            new PlanPoint(web, flange),
            new PlanPoint(side, flange),
            new PlanPoint(side, top),
            new PlanPoint(-side, top),
            new PlanPoint(-side, flange),
            new PlanPoint(-web, flange),
            new PlanPoint(-web, -flange),
            new PlanPoint(-side, -flange));
    }

    private static PlanRegion CreateSquareTube(double width, double thickness)
    {
        var outerSize = width * MetersInInch;
        var innerSize = outerSize - 2 * thickness * MetersInInch;

        return CreateCenteredRectangle(outerSize, outerSize).Cut(new PlanPoint(-innerSize / 2, -innerSize / 2), innerSize, innerSize);
    }
}
