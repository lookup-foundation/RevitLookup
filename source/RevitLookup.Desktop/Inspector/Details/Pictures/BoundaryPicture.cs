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

using System.Globalization;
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
    ///     Gets the points of each closed loop.
    /// </summary>
    public required IReadOnlyList<IReadOnlyList<BoundaryPoint>> Loops { get; init; }

    /// <summary>
    ///     Gets the points of each segment.
    /// </summary>
    public required IReadOnlyList<IReadOnlyList<BoundaryPoint>> Segments { get; init; }

    /// <summary>
    ///     Gets the area inside the boundary.
    /// </summary>
    /// <remarks>The largest loop is the outline of the room, and the others are the holes in it.</remarks>
    public required double SquareMeters { get; init; }

    /// <summary>
    ///     Gets the text below the drawing.
    /// </summary>
    public string Caption => string.Create(CultureInfo.InvariantCulture, $"{SquareMeters:0.##} m², {Segments.Count:N0} {(Segments.Count == 1 ? "segment" : "segments")}");

    /// <summary>
    ///     Creates a <see cref="BoundaryPicture" /> from the data of a descriptor.
    /// </summary>
    /// <param name="preview">The data.</param>
    /// <returns>The <see cref="BoundaryPicture" />, or <see langword="null" /> if no loop has an area.</returns>
    public static BoundaryPicture? Create(RoomBoundaryPreview preview)
    {
        // The end of a segment is the start of the next one
        var loops = preview.Loops.Select(loop => loop.Segments.SelectMany(segment => segment.Points.SkipLast(1)).ToArray()).Where(points => points.Length > 2).ToArray();
        if (loops.Length == 0)
        {
            return null;
        }

        var areas = loops.Select(GetArea).ToArray();

        return new BoundaryPicture
        {
            Loops = loops,
            Segments = preview.Loops.SelectMany(loop => loop.Segments).Select(segment => segment.Points).ToArray(),
            SquareMeters = (2 * areas.Max() - areas.Sum()) / SquareMillimetersPerSquareMeter
        };
    }

    private static double GetArea(IReadOnlyList<BoundaryPoint> points)
    {
        var nextPoints = points.Skip(1).Concat(points.Take(1));

        return Math.Abs(points.Zip(nextPoints, (start, end) => start.XMillimeters * end.YMillimeters - end.XMillimeters * start.YMillimeters).Sum()) / 2;
    }
}
