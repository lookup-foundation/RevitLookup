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
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Building;

/// <summary>
///     Represents the outline of a room or a floor with a corner at the origin.
/// </summary>
/// <param name="Region">The figure.</param>
/// <param name="BaseWidth">The width of the rectangle at the origin that the figure contains completely, in meters.</param>
/// <param name="BaseDepth">The depth of this rectangle in meters.</param>
internal readonly record struct PlanOutline(PlanRegion Region, double BaseWidth, double BaseDepth)
{
    /// <summary>
    ///     Creates an outline.
    /// </summary>
    /// <param name="shape">The shape. If the sizes are too small for a recess, the outline is a rectangle.</param>
    /// <param name="width">The size along the X axis.</param>
    /// <param name="depth">The size along the Y axis.</param>
    /// <param name="minimumPart">The smallest width of the part beside a recess.</param>
    /// <param name="random">The generator that selects the size of the recess.</param>
    /// <returns>The outline.</returns>
    public static PlanOutline Create(PlanShape shape, double width, double depth, double minimumPart, Randomizer random)
    {
        if (shape is PlanShape.Rounded)
        {
            return new PlanOutline(CreateRounded(width, depth), width - depth / 2, depth);
        }

        // The recess is as wide as the smallest part at least, and a U has a part on each side of it
        var partCount = shape is PlanShape.U ? 2 : 1;
        if (shape is PlanShape.Rectangle || width < minimumPart * (partCount + 1) || depth < minimumPart * 2)
        {
            return new PlanOutline(PlanRegion.CreateRectangle(width, depth), width, depth);
        }

        var recess = random.Length(minimumPart, width - minimumPart * partCount);
        var baseDepth = random.Length(minimumPart, depth - minimumPart);

        return new PlanOutline(shape switch
        {
            PlanShape.L => CreateL(width, depth, width - recess, baseDepth),
            PlanShape.T => CreateT(width, depth, recess / 2, baseDepth),
            _ => CreateU(width, depth, (width - recess) / 2, baseDepth)
        }, width, baseDepth);
    }

    private static PlanRegion CreateL(double width, double depth, double partWidth, double baseDepth)
    {
        return PlanRegion.CreatePolygon(new PlanPoint(0, 0), new PlanPoint(width, 0), new PlanPoint(width, baseDepth), new PlanPoint(partWidth, baseDepth), new PlanPoint(partWidth, depth), new PlanPoint(0, depth));
    }

    private static PlanRegion CreateT(double width, double depth, double recess, double baseDepth)
    {
        return PlanRegion.CreatePolygon(
            new PlanPoint(0, 0),
            new PlanPoint(width, 0),
            new PlanPoint(width, baseDepth),
            new PlanPoint(width - recess, baseDepth),
            new PlanPoint(width - recess, depth),
            new PlanPoint(recess, depth),
            new PlanPoint(recess, baseDepth),
            new PlanPoint(0, baseDepth));
    }

    private static PlanRegion CreateU(double width, double depth, double partWidth, double baseDepth)
    {
        return PlanRegion.CreatePolygon(
            new PlanPoint(0, 0),
            new PlanPoint(width, 0),
            new PlanPoint(width, depth),
            new PlanPoint(width - partWidth, depth),
            new PlanPoint(width - partWidth, baseDepth),
            new PlanPoint(partWidth, baseDepth),
            new PlanPoint(partWidth, depth),
            new PlanPoint(0, depth));
    }

    private static PlanRegion CreateRounded(double width, double depth)
    {
        var radius = depth / 2;
        var end = width - radius;

        return new PlanRegion(
        [
            new PlanLine(new PlanPoint(0, 0), new PlanPoint(end, 0)),
            new PlanArc(new PlanPoint(end, radius), radius, -Math.PI / 2, Math.PI),
            new PlanLine(new PlanPoint(end, depth), new PlanPoint(0, depth)),
            new PlanLine(new PlanPoint(0, depth), new PlanPoint(0, 0))
        ]);
    }
}
