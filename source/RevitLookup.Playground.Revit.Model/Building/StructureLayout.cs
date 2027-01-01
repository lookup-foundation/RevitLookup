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
        var part = BuildingPart.Select(random);
        var (lineCount, rowCount) = (GetBayCount(part.Width) + 1, GetBayCount(part.Depth) + 1);
        var (line, row) = (column.Index % lineCount, column.Index / lineCount % rowCount);
        var transform = new PlanTransform(random.Int(0, 1) * PlanTransform.RightAngle, BuildingLayout.Bay * line, BuildingLayout.Bay * row).Then(part.Transform);
        var frame = SolidFrame.CreateHorizontal(column.Level!.ElevationMeters);

        return ElementGeometry.Create(new SampleSolid(CreateSection(column.Name).Move(transform), frame, BuildingLayout.StoreyHeight)) with
        {
            Position = frame.Place(new PlanPoint(transform.X, transform.Y)),
            Angle = transform.Angle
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
        var part = BuildingPart.Select(random);
        var isAlongPart = random.Bool();
        var bayCount = GetBayCount(isAlongPart ? part.Width : part.Depth);
        var bay = random.Int(0, bayCount - 1);
        var line = random.Int(0, GetBayCount(isAlongPart ? part.Depth : part.Width));
        var length = BuildingLayout.Bay * random.Int(1, Math.Min(2, bayCount - bay));

        var section = CreateSection(beam.Name);
        var top = beam.Level!.ElevationMeters + BuildingLayout.StoreyHeight - SlabThickness;
        var corner = part.Transform.Apply(isAlongPart ? new PlanPoint(BuildingLayout.Bay * bay, BuildingLayout.Bay * line) : new PlanPoint(BuildingLayout.Bay * line, BuildingLayout.Bay * bay));
        var start = new SpacePoint(corner.X, corner.Y, top);
        var angle = part.Transform.Angle + (isAlongPart ? 0 : PlanTransform.RightAngle);
        var frame = SolidFrame.CreateVertical(start, angle);
        var height = section.Outline.Max(static curve => curve.Start.Y);

        return ElementGeometry.Create(new SampleSolid(section.Move(new PlanTransform(0, 0, -height)), frame, length)) with
        {
            Axis = SpaceCurve.CreateLine(start, start + frame.Direction * length, length),
            Angle = angle
        };
    }

    private static int GetBayCount(double length)
    {
        return (int)(length / BuildingLayout.Bay);
    }

    private static PlanRegion CreateCenteredRectangle(double width, double height)
    {
        return PlanRegion.CreateRectangle(width, height).Move(new PlanTransform(0, -width / 2, -height / 2));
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
