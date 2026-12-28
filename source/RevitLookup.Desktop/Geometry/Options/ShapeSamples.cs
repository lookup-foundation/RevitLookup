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
    ///     Gets a terrain of 18 triangles.
    /// </summary>
    public static ShapePreview Mesh { get; } = Create(
        ShapeKind.Mesh,
        [
            (0, 0, 0), (1.5, 0, 0.35), (3, 0, 0.2), (4.5, 0, 0),
            (0, 1.5, 0.3), (1.5, 1.5, 1), (3, 1.5, 0.7), (4.5, 1.5, 0.2),
            (0, 3, 0.15), (1.5, 3, 0.65), (3, 3, 1.1), (4.5, 3, 0.35),
            (0, 4.5, 0), (1.5, 4.5, 0.2), (3, 4.5, 0.4), (4.5, 4.5, 0.1)
        ]) with
    {
        Triangles =
        [
            0, 1, 5, 0, 5, 4,
            1, 2, 6, 1, 6, 5,
            2, 3, 7, 2, 7, 6,
            4, 5, 9, 4, 9, 8,
            5, 6, 10, 5, 10, 9,
            6, 7, 11, 6, 11, 10,
            8, 9, 13, 8, 13, 12,
            9, 10, 14, 9, 14, 13,
            10, 11, 15, 10, 15, 14
        ]
    };

    /// <summary>
    ///     Gets a solid with the form of a step.
    /// </summary>
    public static ShapePreview Solid { get; } = Create(
        ShapeKind.Solid,
        [
            (0, 0, 0), (4, 0, 0), (4, 0, 1), (2, 0, 1), (2, 0, 2), (0, 0, 2),
            (0, 3, 0), (4, 3, 0), (4, 3, 1), (2, 3, 1), (2, 3, 2), (0, 3, 2)
        ]) with
    {
        Triangles =
        [
            0, 1, 2, 0, 2, 3, 0, 3, 4, 0, 4, 5,
            6, 8, 7, 6, 9, 8, 6, 10, 9, 6, 11, 10,
            0, 6, 7, 0, 7, 1,
            1, 7, 8, 1, 8, 2,
            2, 8, 9, 2, 9, 3,
            3, 9, 10, 3, 10, 4,
            4, 10, 11, 4, 11, 5,
            5, 11, 6, 5, 6, 0
        ],
        Lines =
        [
            [0, 1, 2, 3, 4, 5, 0],
            [6, 7, 8, 9, 10, 11, 6],
            [0, 6],
            [1, 7],
            [2, 8],
            [3, 9],
            [4, 10],
            [5, 11]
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
