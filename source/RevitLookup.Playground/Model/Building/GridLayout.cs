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
using RevitLookup.Playground.Model.Geometry;

namespace RevitLookup.Playground.Model.Building;

/// <summary>
///     Places the grid lines of the building and the arc in front of its entrance.
/// </summary>
internal static class GridLayout
{
    private const int NumberedLineCount = 8;
    private const int LineCount = 13;

    /// <summary>
    ///     Creates the geometry of a grid line.
    /// </summary>
    /// <param name="index">The index of the line.</param>
    /// <param name="random">The generator of the line.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry Create(int index, Randomizer random)
    {
        var start = -random.Length(1.5, 3);
        var extension = random.Length(1.5, 3);

        PlanCurve axis = index switch
        {
            < NumberedLineCount => new PlanLine(new PlanPoint(BuildingLayout.Bay * index, start), new PlanPoint(BuildingLayout.Bay * index, BuildingLayout.Depth + extension)),
            < LineCount => new PlanLine(new PlanPoint(start, BuildingLayout.Bay * (index - NumberedLineCount)), new PlanPoint(BuildingLayout.Width + extension, BuildingLayout.Bay * (index - NumberedLineCount))),
            _ => new PlanArc(new PlanPoint(BuildingLayout.Width / 2, BuildingLayout.Depth), BuildingLayout.Bay, 0, Math.PI)
        };

        return ElementGeometry.Create(SolidFrame.CreateHorizontal(elevation: 0).Place(axis));
    }
}
