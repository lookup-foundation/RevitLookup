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
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents a geometry that Revit can also draw in its views.
/// </summary>
internal sealed record ShapePicture : Picture
{
    /// <summary>
    ///     The length of an axis of a point in relation to the half side of its planes.
    /// </summary>
    /// <remarks>The add-in draws the axes with the same relation.</remarks>
    private const double PointAxisLength = 1.8;

    private ShapePicture()
    {
    }

    /// <summary>
    ///     Gets the kind of the geometry.
    /// </summary>
    public required ShapeKind Kind { get; init; }

    /// <summary>
    ///     Gets the identifier of the object that has the geometry.
    /// </summary>
    public string ObjectId { get; private init; } = string.Empty;

    /// <summary>
    ///     Gets the identifier of the document of the object.
    /// </summary>
    public required string DocumentId { get; init; }

    /// <summary>
    ///     Gets the path that opens the object.
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    ///     Gets the name of the object.
    /// </summary>
    public string Name { get; private init; } = string.Empty;

    /// <summary>
    ///     Gets the figures.
    /// </summary>
    public required IReadOnlyList<ShapeElement> Elements { get; init; }

    /// <summary>
    ///     Gets the figures that determine the scale of the drawing, or <see langword="null" /> if <see cref="Elements" /> determine it.
    /// </summary>
    public IReadOnlyList<ShapeElement>? Frame { get; private init; }

    /// <summary>
    ///     Creates a <see cref="ShapePicture" /> from the data of an object.
    /// </summary>
    /// <param name="preview">The data.</param>
    /// <param name="inspectedObject">The object.</param>
    /// <returns>The <see cref="ShapePicture" />, or <see langword="null" /> if the data contains nothing to draw.</returns>
    public static ShapePicture? Create(ShapePreview preview, InspectedObject inspectedObject)
    {
        return Create(preview) is { } picture ? picture with { ObjectId = inspectedObject.ObjectId, Name = inspectedObject.Name } : null;
    }

    /// <summary>
    ///     Creates a <see cref="ShapePicture" /> without an object.
    /// </summary>
    /// <param name="preview">The data.</param>
    /// <returns>The <see cref="ShapePicture" />, or <see langword="null" /> if the data contains nothing to draw.</returns>
    public static ShapePicture? Create(ShapePreview preview)
    {
        var elements = CreateElements(preview).ToArray();

        return elements.Length == 0 ? null : new ShapePicture { Kind = preview.ShapeKind, DocumentId = preview.DocumentId, Path = preview.Path, Elements = elements };
    }

    /// <summary>
    ///     Creates a <see cref="ShapePicture" /> with the sizes of a look.
    /// </summary>
    /// <param name="preview">The data.</param>
    /// <param name="style">The look with the sizes.</param>
    /// <param name="largestStyle">The look with the largest sizes, for which the drawing has space.</param>
    /// <returns>The <see cref="ShapePicture" />, or <see langword="null" /> if the data contains nothing to draw.</returns>
    public static ShapePicture? Create(ShapePreview preview, ShapeStyle style, ShapeStyle largestStyle)
    {
        return Create(preview) is { } picture ? picture with { Elements = ShapeSizing.Apply(picture.Elements, style), Frame = ShapeSizing.Apply(picture.Elements, largestStyle) } : null;
    }

    private static IEnumerable<ShapeElement> CreateElements(ShapePreview preview)
    {
        var points = preview.Points.Select(static point => new Vector3D(point.XMillimeters, point.YMillimeters, point.ZMillimeters)).ToArray();
        var lines = preview.Lines.Select(line => line.Select(index => points[index]).ToArray()).ToArray();
        var corners = preview.Triangles.Select(index => points[index]).ToArray();

        return preview.ShapeKind switch
        {
            ShapeKind.BoundingBox when points is [var min, var max] => CreateBox(min, max),
            ShapeKind.Solid when corners.Length > 0 || lines.Length > 0 => [CreateSurface(corners), new ShapeEdges(ShapePart.Edges, lines)],
            ShapeKind.Face or ShapeKind.Mesh when corners.Length > 0 => [CreateSurface(corners), new ShapeTriangles(corners), .. CreateNormal(corners)],
            ShapeKind.Face or ShapeKind.Mesh when lines.Length > 0 => [new ShapeEdges(ShapePart.Mesh, lines)],
            ShapeKind.Curve or ShapeKind.CurveLoop when lines.Length > 0 => [new ShapeTube(lines), new ShapeCurves(lines), new ShapeDirections(lines)],
            ShapeKind.Point when points.Length > 0 => CreatePoint(),
            _ => []
        };
    }

    private static ShapeSurface CreateSurface(Vector3D[] corners)
    {
        return new ShapeSurface(ShapePart.Surface, ShapePart.Surface, corners);
    }

    private static IEnumerable<ShapeElement> CreateBox(Vector3D min, Vector3D max)
    {
        Vector3D[] corners =
        [
            new(min.X, min.Y, min.Z),
            new(max.X, min.Y, min.Z),
            new(max.X, max.Y, min.Z),
            new(min.X, max.Y, min.Z),
            new(min.X, min.Y, max.Z),
            new(max.X, min.Y, max.Z),
            new(max.X, max.Y, max.Z),
            new(min.X, max.Y, max.Z)
        ];
        int[] triangles =
        [
            0, 3, 2, 0, 2, 1,
            4, 5, 6, 4, 6, 7,
            0, 1, 5, 0, 5, 4,
            1, 2, 6, 1, 6, 5,
            2, 3, 7, 2, 7, 6,
            3, 0, 4, 3, 4, 7
        ];
        int[][] edges =
        [
            [0, 1, 2, 3, 0],
            [4, 5, 6, 7, 4],
            [0, 4],
            [1, 5],
            [2, 6],
            [3, 7]
        ];

        return
        [
            CreateSurface(Select(triangles)),
            new ShapeEdges(ShapePart.Edges, edges.Select(Select).ToArray()),
            new ShapeCornerAxes(min, Sign: 1),
            new ShapeCornerAxes(max, Sign: -1)
        ];

        Vector3D[] Select(int[] indices) => indices.Select(index => corners[index]).ToArray();
    }

    // The length of the cross product is proportional to the area of its triangle. A closed mesh has no common normal.
    private static IEnumerable<ShapeElement> CreateNormal(Vector3D[] corners)
    {
        var normal = default(Vector3D);
        var center = default(Vector3D);
        var area = 0d;

        for (var index = 0; index < corners.Length; index += 3)
        {
            var (first, second, third) = (corners[index], corners[index + 1], corners[index + 2]);
            var product = (second - first).Cross(third - first);
            var length = product.Length;

            normal += product;
            center += (first + second + third) * (length / 3);
            area += length;
        }

        return normal.Length > area / 2 ? [new ShapeNormal(center * (1 / area), Vector3D.Normalize(normal))] : [];
    }

    private static IEnumerable<ShapeElement> CreatePoint()
    {
        var (x, y, z) = (new Vector3D(1, 0, 0), new Vector3D(0, 1, 0), new Vector3D(0, 0, 1));

        return
        [
            CreatePlane(ShapePart.XAxis, x, y),
            CreatePlane(ShapePart.YAxis, y, z),
            CreatePlane(ShapePart.ZAxis, z, x),
            new ShapeAxis(ShapePart.XAxis, x * PointAxisLength),
            new ShapeAxis(ShapePart.YAxis, y * PointAxisLength),
            new ShapeAxis(ShapePart.ZAxis, z * PointAxisLength)
        ];

        static ShapeSurface CreatePlane(ShapePart axis, Vector3D direction, Vector3D side)
        {
            var (first, second, third, fourth) = (direction + side, side - direction, -direction - side, direction - side);

            return new ShapeSurface(ShapePart.Planes, axis, [first, second, third, first, third, fourth]);
        }
    }
}
