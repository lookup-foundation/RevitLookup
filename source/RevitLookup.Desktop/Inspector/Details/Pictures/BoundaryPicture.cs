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

using RevitLookup.Contracts.Inspection.Previews;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents the boundary of a room.
/// </summary>
internal sealed record BoundaryPicture : Picture
{
    private const double SquareMillimetersPerSquareMeter = 1_000_000;

    private BoundaryPicture()
    {
    }

    /// <summary>
    ///     Gets the closed loops of the boundary.
    /// </summary>
    public required IReadOnlyList<BoundaryLoop> Loops { get; init; }

    /// <summary>
    ///     Gets the area inside the boundary.
    /// </summary>
    /// <remarks>The largest loop is the outline of the room, and the others are the holes in it.</remarks>
    public required double SquareMeters { get; init; }

    /// <summary>
    ///     Creates a <see cref="BoundaryPicture" /> from the data of a descriptor.
    /// </summary>
    /// <param name="preview">The data.</param>
    /// <returns>The <see cref="BoundaryPicture" />, or <see langword="null" /> if no loop has an area.</returns>
    public static BoundaryPicture? Create(RoomBoundaryPreview preview)
    {
        var loops = preview.Loops.Where(loop => loop.Points.Count > 2).ToArray();
        if (loops.Length == 0)
        {
            return null;
        }

        var areas = loops.Select(loop => GetArea(loop.Points)).ToArray();

        return new BoundaryPicture { Loops = loops, SquareMeters = (2 * areas.Max() - areas.Sum()) / SquareMillimetersPerSquareMeter };
    }

    private static double GetArea(IReadOnlyList<BoundaryPoint> points)
    {
        var nextPoints = points.Skip(1).Concat(points.Take(1));

        return Math.Abs(points.Zip(nextPoints, (start, end) => start.XMillimeters * end.YMillimeters - end.XMillimeters * start.YMillimeters).Sum()) / 2;
    }
}
