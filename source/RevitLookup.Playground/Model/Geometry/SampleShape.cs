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
using RevitLookup.Playground.Model.Elements;

namespace RevitLookup.Playground.Model.Geometry;

/// <summary>
///     Represents the geometry that the emulated Revit draws in its views.
/// </summary>
/// <param name="Kind">The kind of the geometry.</param>
/// <param name="Points">The points of the geometry.</param>
internal sealed record SampleShape(ShapeKind Kind, IReadOnlyList<ShapePoint> Points)
{
    /// <summary>
    ///     The number of the cells along the side of a mesh.
    /// </summary>
    private const int MeshCellCount = 4;

    private static readonly int[] BoxTriangles =
    [
        0, 2, 1, 0, 3, 2,
        4, 5, 6, 4, 6, 7,
        0, 1, 5, 0, 5, 4,
        1, 2, 6, 1, 6, 5,
        2, 3, 7, 2, 7, 6,
        3, 0, 4, 3, 4, 7
    ];

    private static readonly int[][] BoxEdges =
    [
        [0, 1],
        [1, 2],
        [2, 3],
        [3, 0],
        [4, 5],
        [5, 6],
        [6, 7],
        [7, 4],
        [0, 4],
        [1, 5],
        [2, 6],
        [3, 7]
    ];

    /// <summary>
    ///     Gets or initializes the triangles, three positions in <see cref="Points" /> for each.
    /// </summary>
    public IReadOnlyList<int> Triangles { get; init; } = [];

    /// <summary>
    ///     Gets or initializes the lines, the positions in <see cref="Points" /> for each.
    /// </summary>
    public IReadOnlyList<IReadOnlyList<int>> Lines { get; init; } = [];

    /// <summary>
    ///     Creates the box around an element.
    /// </summary>
    /// <param name="footprint">The box of the element.</param>
    /// <returns>The shape.</returns>
    public static SampleShape CreateBox(Footprint footprint)
    {
        var corners = CreateCorners(footprint);

        return new SampleShape(ShapeKind.BoundingBox, [corners[0], corners[6]]);
    }

    /// <summary>
    ///     Creates the solid of an element.
    /// </summary>
    /// <param name="footprint">The box of the element.</param>
    /// <returns>The shape.</returns>
    public static SampleShape CreateSolid(Footprint footprint)
    {
        return new SampleShape(ShapeKind.Solid, CreateCorners(footprint)) { Triangles = BoxTriangles, Lines = BoxEdges };
    }

    /// <summary>
    ///     Creates the vertical face of an element.
    /// </summary>
    /// <param name="footprint">The box of the element.</param>
    /// <returns>The shape.</returns>
    public static SampleShape CreateFace(Footprint footprint)
    {
        return new SampleShape(ShapeKind.Face, CreateSide(footprint)) { Triangles = [0, 1, 2, 0, 2, 3], Lines = [[0, 1, 2, 3, 0]] };
    }

    /// <summary>
    ///     Creates the boundary of the vertical face of an element.
    /// </summary>
    /// <param name="footprint">The box of the element.</param>
    /// <returns>The shape.</returns>
    public static SampleShape CreateCurveLoop(Footprint footprint)
    {
        return new SampleShape(ShapeKind.CurveLoop, CreateSide(footprint)) { Lines = [[0, 1, 2, 3, 0]] };
    }

    /// <summary>
    ///     Creates the mesh of the vertical face of an element.
    /// </summary>
    /// <param name="footprint">The box of the element.</param>
    /// <returns>The shape.</returns>
    public static SampleShape CreateMesh(Footprint footprint)
    {
        var side = CreateSide(footprint);
        var points = new List<ShapePoint>();
        var triangles = new List<int>();

        for (var row = 0; row <= MeshCellCount; row++)
        {
            for (var column = 0; column <= MeshCellCount; column++)
            {
                points.Add(new ShapePoint
                {
                    XMillimeters = double.Lerp(side[0].XMillimeters, side[1].XMillimeters, (double)column / MeshCellCount),
                    YMillimeters = double.Lerp(side[0].YMillimeters, side[1].YMillimeters, (double)column / MeshCellCount),
                    ZMillimeters = double.Lerp(side[0].ZMillimeters, side[3].ZMillimeters, (double)row / MeshCellCount)
                });

                if (row < MeshCellCount && column < MeshCellCount)
                {
                    var corner = row * (MeshCellCount + 1) + column;
                    var nextRowCorner = corner + MeshCellCount + 1;
                    triangles.AddRange([corner, corner + 1, nextRowCorner + 1, corner, nextRowCorner + 1, nextRowCorner]);
                }
            }
        }

        return new SampleShape(ShapeKind.Mesh, points) { Triangles = triangles };
    }

    /// <summary>
    ///     Creates the line in the middle of an element.
    /// </summary>
    /// <param name="footprint">The box of the element.</param>
    /// <returns>The shape.</returns>
    public static SampleShape CreateLine(Footprint footprint)
    {
        var middleX = footprint.X + footprint.Width / 2;
        var middleY = footprint.Y + footprint.Depth / 2;
        ShapePoint[] points = footprint.IsHorizontal
            ? [CreatePoint(footprint.X, middleY, footprint.Bottom), CreatePoint(footprint.X + footprint.Width, middleY, footprint.Bottom)]
            : [CreatePoint(middleX, footprint.Y, footprint.Bottom), CreatePoint(middleX, footprint.Y + footprint.Depth, footprint.Bottom)];

        return new SampleShape(ShapeKind.Curve, points) { Lines = [[0, 1]] };
    }

    private static ShapePoint[] CreateSide(Footprint footprint)
    {
        var top = footprint.Bottom + footprint.Height;
        var endX = footprint.IsHorizontal ? footprint.X + footprint.Width : footprint.X;
        var endY = footprint.IsHorizontal ? footprint.Y : footprint.Y + footprint.Depth;

        return
        [
            CreatePoint(footprint.X, footprint.Y, footprint.Bottom),
            CreatePoint(endX, endY, footprint.Bottom),
            CreatePoint(endX, endY, top),
            CreatePoint(footprint.X, footprint.Y, top)
        ];
    }

    private static ShapePoint[] CreateCorners(Footprint footprint)
    {
        var endX = footprint.X + footprint.Width;
        var endY = footprint.Y + footprint.Depth;
        var top = footprint.Bottom + footprint.Height;

        return
        [
            CreatePoint(footprint.X, footprint.Y, footprint.Bottom),
            CreatePoint(endX, footprint.Y, footprint.Bottom),
            CreatePoint(endX, endY, footprint.Bottom),
            CreatePoint(footprint.X, endY, footprint.Bottom),
            CreatePoint(footprint.X, footprint.Y, top),
            CreatePoint(endX, footprint.Y, top),
            CreatePoint(endX, endY, top),
            CreatePoint(footprint.X, endY, top)
        ];
    }

    private static ShapePoint CreatePoint(double x, double y, double z)
    {
        return new ShapePoint { XMillimeters = Convert(x), YMillimeters = Convert(y), ZMillimeters = Convert(z) };

        static double Convert(double meters) => Math.Round(meters * 1000, 3);
    }
}
