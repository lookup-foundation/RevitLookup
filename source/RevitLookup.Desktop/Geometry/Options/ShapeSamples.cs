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

using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection.Previews;

namespace RevitLookup.Desktop.Geometry.Options;

/// <summary>
///     Contains the examples of the geometry for the settings.
/// </summary>
internal static class ShapeSamples
{
    /// <summary>
    ///     Gets a box.
    /// </summary>
    public static ShapePreview Box { get; } = Create(ShapeKind.BoundingBox, [(0, 0, 0), (4, 3, 2)]);

    /// <summary>
    ///     Gets a vertical face of two triangles.
    /// </summary>
    public static ShapePreview Face { get; } = Create(ShapeKind.Face, [(0, 0, 0), (4, 0, 0), (4, 0, 3), (0, 0, 3)]) with
    {
        Triangles =
        [
            0, 1, 2,
            0, 2, 3
        ]
    };

    /// <summary>
    ///     Gets a vertical mesh of four triangles.
    /// </summary>
    public static ShapePreview Mesh { get; } = Create(ShapeKind.Mesh, [(0, 0, 0), (4, 0, 0), (4, 0, 3), (0, 0, 3), (2, 0, 1.5)]) with
    {
        Triangles =
        [
            0, 1, 4,
            1, 2, 4,
            2, 3, 4,
            3, 0, 4
        ]
    };

    /// <summary>
    ///     Gets a solid with six sides.
    /// </summary>
    public static ShapePreview Solid { get; } = Create(ShapeKind.Solid, [(0, 0, 0), (4, 0, 0), (4, 3, 0), (0, 3, 0), (0, 0, 2), (4, 0, 2), (4, 3, 2), (0, 3, 2)]) with
    {
        Triangles =
        [
            0, 2, 1, 0, 3, 2,
            4, 5, 6, 4, 6, 7,
            0, 1, 5, 0, 5, 4,
            1, 2, 6, 1, 6, 5,
            2, 3, 7, 2, 7, 6,
            3, 0, 4, 3, 4, 7
        ],
        Lines =
        [
            [0, 1, 2, 3, 0],
            [4, 5, 6, 7, 4],
            [0, 4],
            [1, 5],
            [2, 6],
            [3, 7]
        ]
    };

    /// <summary>
    ///     Gets a curve of three segments.
    /// </summary>
    public static ShapePreview Curve { get; } = Create(ShapeKind.Curve, [(0, 0, 0), (3, 1, 0), (4, 4, 0), (8, 4, 0)]) with
    {
        Lines = [[0, 1, 2, 3]]
    };

    /// <summary>
    ///     Gets a closed chain of four curves.
    /// </summary>
    public static ShapePreview CurveLoop { get; } = Create(ShapeKind.CurveLoop, [(0, 0, 0), (6, 0, 0), (6, 4, 0), (0, 4, 0)]) with
    {
        Lines = [[0, 1, 2, 3, 0]]
    };

    /// <summary>
    ///     Gets a point.
    /// </summary>
    public static ShapePreview Point { get; } = Create(ShapeKind.Point, [(0, 0, 0)]);

    private static ShapePreview Create(ShapeKind kind, IEnumerable<(double X, double Y, double Z)> points)
    {
        return new ShapePreview
        {
            ShapeKind = kind,
            DocumentId = string.Empty,
            Path = string.Empty,
            Points = points.Select(static point => new ShapePoint { XMillimeters = point.X * 1000, YMillimeters = point.Y * 1000, ZMillimeters = point.Z * 1000 }).ToArray()
        };
    }
}
