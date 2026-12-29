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

namespace RevitLookup.Playground.Revit.Model.Geometry;

/// <summary>
///     Represents the geometry that the emulated Revit draws in its views.
/// </summary>
/// <param name="Kind">The kind of the geometry.</param>
/// <param name="Points">The points of the geometry.</param>
internal sealed record SampleShape(ShapeKind Kind, IReadOnlyList<ShapePoint> Points)
{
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
    /// <param name="box">The box.</param>
    /// <returns>The shape.</returns>
    public static SampleShape Create(ElementBox box)
    {
        return new SampleShape(ShapeKind.BoundingBox, [Convert(box.Minimum), Convert(box.Maximum)]);
    }

    /// <summary>
    ///     Creates the drawing of a solid.
    /// </summary>
    /// <param name="solid">The solid.</param>
    /// <returns>The shape.</returns>
    public static SampleShape Create(SampleSolid solid)
    {
        return Create(ShapeKind.Solid, solid.Edges.Select(static edge => edge.Points), solid.Faces.SelectMany(static face => face.Triangles));
    }

    /// <summary>
    ///     Creates the drawing of a face.
    /// </summary>
    /// <param name="face">The face.</param>
    /// <returns>The shape.</returns>
    public static SampleShape Create(SolidFace face)
    {
        return Create(ShapeKind.Face, face.Loops.Select(GetPoints), face.Triangles);
    }

    /// <summary>
    ///     Creates the drawing of a line or an arc.
    /// </summary>
    /// <param name="curve">The curve.</param>
    /// <returns>The shape.</returns>
    public static SampleShape Create(SpaceCurve curve)
    {
        return Create(ShapeKind.Curve, [curve.Points], []);
    }

    /// <summary>
    ///     Creates the drawing of a closed loop.
    /// </summary>
    /// <param name="loop">The curves of the loop.</param>
    /// <returns>The shape.</returns>
    public static SampleShape CreateCurveLoop(IReadOnlyList<SpaceCurve> loop)
    {
        return Create(ShapeKind.CurveLoop, [GetPoints(loop)], []);
    }

    /// <summary>
    ///     Creates the drawing of the mesh of a face.
    /// </summary>
    /// <param name="face">The face.</param>
    /// <returns>The shape.</returns>
    public static SampleShape CreateMesh(SolidFace face)
    {
        return Create(ShapeKind.Mesh, [], face.MeshTriangles);
    }

    private static SampleShape Create(ShapeKind kind, IEnumerable<IEnumerable<SpacePoint>> lines, IEnumerable<SpacePoint> triangles)
    {
        var points = new List<ShapePoint>();
        var positions = new Dictionary<ShapePoint, int>();

        return new SampleShape(kind, points)
        {
            Lines = [.. lines.Select(line => (IReadOnlyList<int>)[.. line.Select(GetPosition)])],
            Triangles = [.. triangles.Select(GetPosition)]
        };

        int GetPosition(SpacePoint spacePoint)
        {
            var point = Convert(spacePoint);
            if (positions.TryAdd(point, points.Count))
            {
                points.Add(point);
            }

            return positions[point];
        }
    }

    private static IEnumerable<SpacePoint> GetPoints(IReadOnlyList<SpaceCurve> loop)
    {
        return loop.SelectMany(static curve => curve.Points.SkipLast(1)).Append(loop[0].Start);
    }

    private static ShapePoint Convert(SpacePoint point)
    {
        return new ShapePoint { XMillimeters = ToMillimeters(point.X), YMillimeters = ToMillimeters(point.Y), ZMillimeters = ToMillimeters(point.Z) };

        static double ToMillimeters(double meters) => Math.Round(meters * 1000, 3);
    }
}
