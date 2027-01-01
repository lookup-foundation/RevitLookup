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
///     Places the grid lines of the two parts of the building and the arc in front of its entrance.
/// </summary>
internal static class GridLayout
{
    private static readonly GridAxis[] Axes =
    [
        .. CreateNumberedAxes(BuildingPart.Main, prefix: string.Empty),
        .. CreateLetteredAxes(BuildingPart.Main, prefix: string.Empty),
        new("F", BuildingPart.Main, Offset: 0, IsNumbered: false) { IsArc = true },
        .. CreateNumberedAxes(BuildingPart.Wing, prefix: "W"),
        .. CreateLetteredAxes(BuildingPart.Wing, prefix: "W")
    ];

    /// <summary>
    ///     Gets the number of the grid lines.
    /// </summary>
    public static int Count => Axes.Length;

    /// <summary>
    ///     Returns the name of a grid line.
    /// </summary>
    /// <param name="index">The index of the line.</param>
    /// <returns>A number for a line across the building, and a letter for a line along it.</returns>
    public static string GetName(int index)
    {
        return Axes[index].Name;
    }

    /// <summary>
    ///     Creates the geometry of a grid line.
    /// </summary>
    /// <param name="index">The index of the line.</param>
    /// <param name="random">The generator of the line.</param>
    /// <returns>The geometry.</returns>
    public static ElementGeometry Create(int index, Randomizer random)
    {
        var axis = Axes[index];
        var start = -random.Length(1.5, 3);
        var extension = random.Length(1.5, 3);

        PlanCurve curve = axis switch
        {
            { IsArc: true } => new PlanArc(new PlanPoint(axis.Part.Width / 2, axis.Part.Depth), BuildingLayout.Bay, 0, Math.PI),
            { IsNumbered: true } => new PlanLine(new PlanPoint(axis.Offset, start), new PlanPoint(axis.Offset, axis.Part.Depth + extension)),
            _ => new PlanLine(new PlanPoint(start, axis.Offset), new PlanPoint(axis.Part.Width + extension, axis.Offset))
        };

        return ElementGeometry.Create(SolidFrame.CreateHorizontal(elevation: 0).Place(curve.Move(axis.Part.Transform)));
    }

    private static IEnumerable<GridAxis> CreateNumberedAxes(BuildingPart part, string prefix)
    {
        return Enumerable.Range(0, (int)(part.Width / BuildingLayout.Bay) + 1).Select(line => new GridAxis($"{prefix}{line + 1}", part, line * BuildingLayout.Bay, IsNumbered: true));
    }

    private static IEnumerable<GridAxis> CreateLetteredAxes(BuildingPart part, string prefix)
    {
        return Enumerable.Range(0, (int)(part.Depth / BuildingLayout.Bay) + 1).Select(line => new GridAxis($"{prefix}{(char)('A' + line)}", part, line * BuildingLayout.Bay, IsNumbered: false));
    }

    private sealed record GridAxis(string Name, BuildingPart Part, double Offset, bool IsNumbered)
    {
        public bool IsArc { get; init; }
    }
}
