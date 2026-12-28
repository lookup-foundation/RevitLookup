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
    private const double BoxAxisShare = 0.12;
    private const double NormalShare = 0.3;
    private const double DirectionStart = 0.45;
    private const double DirectionEnd = 0.6;

    /// <summary>
    ///     The length of an axis of a point in relation to the half side of its planes.
    /// </summary>
    /// <remarks>The add-in draws the axes with the same relation.</remarks>
    private const double PointAxisLength = 1.8;

    private static readonly Vector3D ViewerDirection = new(1, -1, 1);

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
    ///     Gets the text below the drawing.
    /// </summary>
    public string Caption { get; private init; } = string.Empty;

    /// <summary>
    ///     Gets the figures from the farthest one to the nearest one.
    /// </summary>
    public required IReadOnlyList<ShapeElement> Elements { get; init; }

    /// <summary>
    ///     Creates a <see cref="ShapePicture" /> from the data of an object.
    /// </summary>
    /// <param name="preview">The data.</param>
    /// <param name="inspectedObject">The object.</param>
    /// <returns>The <see cref="ShapePicture" />, or <see langword="null" /> if the data contains nothing to draw.</returns>
    public static ShapePicture? Create(ShapePreview preview, InspectedObject inspectedObject)
    {
        // The description of an element is its ID
        return Create(preview) is { } picture
            ? picture with { ObjectId = inspectedObject.ObjectId, Name = inspectedObject.Name, Caption = inspectedObject.Element is null ? inspectedObject.Description ?? string.Empty : FormatSize(preview.Points) }
            : null;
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

    private static IEnumerable<ShapeElement> CreateElements(ShapePreview preview)
    {
        var points = preview.Points.Select(static point => new Vector3D(point.XMillimeters, point.YMillimeters, point.ZMillimeters)).ToArray();
        var lines = preview.Lines.Select(line => line.Select(index => points[index]).ToArray()).ToArray();
        var triangles = preview.Triangles.Chunk(3).Select(triangle => triangle.Select(index => points[index]).ToArray()).ToArray();

        return preview.ShapeKind switch
        {
            ShapeKind.BoundingBox when points is [var min, var max] => CreateBox(min, max),
            ShapeKind.Solid => [..CreateSurfaces(triangles), new ShapeLines(ShapePart.Edges, lines)],
            ShapeKind.Face or ShapeKind.Mesh when triangles.Length > 0 => [..CreateSurfaces(triangles), new ShapeLines(ShapePart.Mesh, triangles.Select(CloseLoop).ToArray()), ..CreateNormal(triangles)],
            ShapeKind.Face or ShapeKind.Mesh when lines.Length > 0 => [new ShapeLines(ShapePart.Mesh, lines)],
            ShapeKind.Curve or ShapeKind.CurveLoop when lines.Length > 0 => [..lines.Select(line => new ShapeTube(line)), new ShapeLines(ShapePart.Curve, lines), new ShapeArrows(ShapePart.Direction, lines.SelectMany(CreateDirections).ToArray())],
            ShapeKind.Point when points.Length > 0 => CreatePoint(),
            _ => []
        };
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
        int[][] sides =
        [
            [0, 3, 2, 1],
            [4, 5, 6, 7],
            [0, 1, 5, 4],
            [1, 2, 6, 5],
            [2, 3, 7, 6],
            [3, 0, 4, 7]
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
        var size = max - min;
        var axisLength = Math.Max(size.X, Math.Max(size.Y, size.Z)) * BoxAxisShare;
        Vector3D[] axes = [new(axisLength, 0, 0), new(0, axisLength, 0), new(0, 0, axisLength)];

        return
        [
            ..CreateSurfaces(sides.Select(Select).ToArray()),
            new ShapeLines(ShapePart.Edges, edges.Select(Select).ToArray()),
            new ShapeLines(ShapePart.Axes, axes.SelectMany(axis => new[] { new[] { min, min + axis }, new[] { max, max - axis } }).ToArray())
        ];

        Vector3D[] Select(int[] indices) => indices.Select(index => corners[index]).ToArray();
    }

    // Two layers show the transparency of a closed surface. Many separate triangles have visible seams.
    private static IEnumerable<ShapeElement> CreateSurfaces(IReadOnlyList<Vector3D[]> polygons)
    {
        var layers = polygons.ToLookup(static polygon => Vector3D.Dot(GetNormal(polygon), ViewerDirection) > 0);

        return new[] { layers[false], layers[true] }.Select(static layer => layer.ToArray()).Where(static layer => layer.Length > 0).Select(static layer => new ShapeSurface(ShapePart.Surface, ShapePart.Surface, layer));
    }

    // The length of the normal of a triangle is proportional to its area. A closed mesh has no common normal.
    private static IEnumerable<ShapeElement> CreateNormal(IReadOnlyList<Vector3D[]> triangles)
    {
        var normals = triangles.Select(GetNormal).ToArray();
        var normal = normals.Aggregate(static (sum, item) => sum + item);
        var area = normals.Sum(static item => item.Length);

        if (normal.Length <= area / 2)
        {
            return [];
        }

        var center = triangles.Zip(normals, static (triangle, item) => (triangle[0] + triangle[1] + triangle[2]) * (item.Length / 3)).Aggregate(static (sum, item) => sum + item) * (1 / area);
        var corners = triangles.SelectMany(static triangle => triangle).ToArray();
        var size = new[] { GetExtent(corners, static corner => corner.X), GetExtent(corners, static corner => corner.Y), GetExtent(corners, static corner => corner.Z) }.Max();

        return [new ShapeArrows(ShapePart.Normals, [(center, center + normal * (size * NormalShare / normal.Length))])];
    }

    private static IEnumerable<(Vector3D Start, Vector3D End)> CreateDirections(Vector3D[] line)
    {
        return line.Zip(line.Skip(1), static (start, end) => (start + (end - start) * DirectionStart, start + (end - start) * DirectionEnd));
    }

    private static IEnumerable<ShapeElement> CreatePoint()
    {
        var (x, y, z) = (new Vector3D(1, 0, 0), new Vector3D(0, 1, 0), new Vector3D(0, 0, 1));
        var elements = new List<(double Depth, ShapeElement Element)>();

        AddPlane(ShapePart.XAxis, x, y);
        AddPlane(ShapePart.YAxis, y, z);
        AddPlane(ShapePart.ZAxis, z, x);
        AddAxis(ShapePart.XAxis, x);
        AddAxis(ShapePart.YAxis, y);
        AddAxis(ShapePart.ZAxis, z);

        return elements.OrderBy(static item => item.Depth).Select(static item => item.Element);

        // The planes intersect, and only their quarters have an order
        void AddPlane(ShapePart axis, Vector3D direction, Vector3D side)
        {
            foreach (var (first, second) in new[] { (direction, side), (direction, -side), (-direction, side), (-direction, -side) })
            {
                elements.Add((Vector3D.Dot(first + second, ViewerDirection) / 2, new ShapeSurface(ShapePart.Planes, axis, [[new Vector3D(0, 0, 0), first, first + second, second]])));
            }
        }

        void AddAxis(ShapePart axis, Vector3D direction)
        {
            var end = direction * PointAxisLength;
            var depth = Vector3D.Dot(direction, ViewerDirection);
            elements.Add((-depth, new ShapeLines(axis, [[-end, new Vector3D(0, 0, 0)]])));
            elements.Add((depth, new ShapeArrows(axis, [(new Vector3D(0, 0, 0), end)])));
        }
    }

    private static Vector3D[] CloseLoop(Vector3D[] corners)
    {
        return [..corners, corners[0]];
    }

    private static Vector3D GetNormal(Vector3D[] polygon)
    {
        var (first, second) = (polygon[1] - polygon[0], polygon[2] - polygon[0]);

        return new Vector3D(first.Y * second.Z - first.Z * second.Y, first.Z * second.X - first.X * second.Z, first.X * second.Y - first.Y * second.X);
    }

    private static double GetExtent(IReadOnlyCollection<Vector3D> points, Func<Vector3D, double> read)
    {
        return points.Max(read) - points.Min(read);
    }

    private static string FormatSize(IReadOnlyList<ShapePoint> points)
    {
        var width = GetSize(static point => point.XMillimeters);
        var depth = GetSize(static point => point.YMillimeters);
        var height = GetSize(static point => point.ZMillimeters);

        return string.Create(CultureInfo.InvariantCulture, $"{width:0.#} × {depth:0.#} × {height:0.#} mm");

        double GetSize(Func<ShapePoint, double> read) => points.Max(read) - points.Min(read);
    }
}
