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

using Avalonia;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents the places of the parts of a <see cref="PointDrawing" />.
/// </summary>
internal sealed record PointLayout
{
    /// <summary>
    ///     Gets the projection for which an axis has the length 1.
    /// </summary>
    public required ShapeProjection Axes { get; init; }

    /// <summary>
    ///     Gets the place of the point.
    /// </summary>
    public required Point Place { get; init; }

    /// <summary>
    ///     Gets the place of the point on the horizontal plane of the origin.
    /// </summary>
    public required Point Foot { get; init; }

    /// <summary>
    ///     Gets the place of the first coordinate on its axis.
    /// </summary>
    public required Point FirstCoordinate { get; init; }

    /// <summary>
    ///     Gets the place of the second coordinate on its axis.
    /// </summary>
    public required Point SecondCoordinate { get; init; }

    /// <summary>
    ///     Gets the names of the axes, each with the value of its coordinate after it.
    /// </summary>
    public required IReadOnlyList<DrawingLabel> Labels { get; init; }
}
