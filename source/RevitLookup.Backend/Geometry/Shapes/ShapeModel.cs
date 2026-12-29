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

namespace RevitLookup.Backend.Geometry.Shapes;

/// <summary>
///     Represents the geometry of an object that Revit draws in its views.
/// </summary>
/// <param name="Kind">The kind of the geometry.</param>
/// <remarks>The model is a copy of the data of Revit. The drawing doesn't call the Revit API to read it.</remarks>
internal closed record ShapeModel(ShapeKind Kind);

/// <summary>
///     Represents a box with sides along the axes of the model.
/// </summary>
/// <param name="Min">The first corner.</param>
/// <param name="Max">The opposite corner.</param>
/// <param name="AxisOffset">The distance from a corner to its arrows along each axis.</param>
internal sealed record BoxModel(ModelVector Min, ModelVector Max, double AxisOffset) : ShapeModel(ShapeKind.BoundingBox);

/// <summary>
///     Represents a face.
/// </summary>
/// <param name="Mesh">The triangles of the face.</param>
/// <param name="VertexNormals">The normal at each vertex of <paramref name="Mesh" />.</param>
/// <param name="Area">The area in square feet.</param>
/// <param name="Center">The point in the middle of the parameters of the face.</param>
/// <param name="Normal">The normal at <paramref name="Center" />.</param>
internal sealed record FaceModel(TriangleMesh Mesh, ModelVector[] VertexNormals, double Area, ModelVector Center, ModelVector Normal) : ShapeModel(ShapeKind.Face);

/// <summary>
///     Represents a mesh.
/// </summary>
/// <param name="Mesh">The triangles.</param>
/// <param name="VertexNormals">The normal at each vertex of <paramref name="Mesh" />.</param>
/// <param name="Area">The area in square feet.</param>
internal sealed record MeshModel(TriangleMesh Mesh, ModelVector[] VertexNormals, double Area) : ShapeModel(ShapeKind.Mesh);

/// <summary>
///     Represents a solid.
/// </summary>
/// <param name="Faces">The triangles of each face.</param>
/// <param name="Edges">The points of each edge.</param>
/// <param name="Center">The point from which the size changes.</param>
/// <param name="Size">The longest side of the box around the solid.</param>
/// <param name="Gap">The addition to <paramref name="Size" /> that separates the drawing from the solid in the view.</param>
internal sealed record SolidModel(IReadOnlyList<TriangleMesh> Faces, IReadOnlyList<ModelVector[]> Edges, ModelVector Center, double Size, double Gap) : ShapeModel(ShapeKind.Solid);

/// <summary>
///     Represents a curve, an edge, or a chain of curves.
/// </summary>
/// <param name="Kind">The kind of the geometry.</param>
/// <param name="Points">Two or more points along the curve.</param>
internal sealed record CurveModel(ShapeKind Kind, ModelVector[] Points) : ShapeModel(Kind)
{
    /// <summary>
    ///     Creates a chain of curves.
    /// </summary>
    /// <param name="curves">The points of each curve in the order of the chain.</param>
    /// <param name="isOpen"><see langword="true" /> if the end of the chain differs from its start; otherwise, <see langword="false" />.</param>
    /// <returns>The chain without the repeated points between two curves. The last point of a closed chain is its first point.</returns>
    public static CurveModel CreateLoop(IEnumerable<ModelVector[]> curves, bool isOpen)
    {
        var points = new List<ModelVector>();

        foreach (var curve in curves)
        {
            foreach (var point in curve)
            {
                if (points.Count == 0 || !(point - points[^1]).IsZero)
                {
                    points.Add(point);
                }
            }
        }

        if (!isOpen && points.Count > 0)
        {
            if (points.Count > 1 && (points[^1] - points[0]).IsZero)
            {
                points.RemoveAt(points.Count - 1);
            }

            points.Add(points[0]);
        }

        return new CurveModel(ShapeKind.CurveLoop, [..points]);
    }
}

/// <summary>
///     Represents a point.
/// </summary>
/// <param name="Position">The point.</param>
internal sealed record PointModel(ModelVector Position) : ShapeModel(ShapeKind.Point);
