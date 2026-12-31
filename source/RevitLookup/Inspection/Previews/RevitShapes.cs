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

using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Descriptors.Previews;

namespace RevitLookup.Inspection.Previews;

/// <summary>
///     Copies the geometry of Revit.
/// </summary>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal static class RevitShapes
{
    /// <summary>
    ///     Copies the geometry that a picture shows.
    /// </summary>
    /// <param name="source">The object of Revit.</param>
    /// <returns>The copy, or <see langword="null" /> if Revit returned no triangles and no points, or if the picture shows no geometry.</returns>
    public static ShapeModel? Convert(PreviewSource source)
    {
        return source switch
        {
            DimensionsSource dimensions => Convert(dimensions.Box),
            ShapeSource { Shape: BoundingBoxXYZ box } => Convert(box),
            ShapeSource { Shape: Face face } => Convert(face),
            ShapeSource { Shape: Mesh mesh } => Convert(mesh),
            ShapeSource { Shape: Solid solid } => Convert(solid),
            ShapeSource { Shape: Curve curve } => ConvertCurve(curve.Tessellate()),
            ShapeSource { Shape: Edge edge } => ConvertCurve(edge.Tessellate()),
            ShapeSource { Shape: CurveLoop curveLoop } => Convert(curveLoop),
            ShapeSource { Shape: XYZ point } => new PointModel(Convert(point)),
            _ => null
        };
    }

    /// <summary>
    ///     Copies a box.
    /// </summary>
    /// <param name="box">The box.</param>
    /// <returns>The copy in the coordinates of the model.</returns>
    /// <remarks>The sides of the copy are parallel to the axes of the model also for a rotated box.</remarks>
    public static BoxModel Convert(BoundingBoxXYZ box)
    {
        return new BoxModel(Convert(box.Transform.OfPoint(box.Min)), Convert(box.Transform.OfPoint(box.Max)), RevitApiContext.Application.ShortCurveTolerance);
    }

    private static FaceModel? Convert(Face face)
    {
        if (face.Triangulate() is not { } mesh)
        {
            return null;
        }

        var triangles = ConvertTriangles(mesh);
        var parameters = face.GetBoundingBox();
        var center = (parameters.Min + parameters.Max) / 2;

        return new FaceModel(triangles, ConvertNormals(mesh, triangles), face.Area, Convert(face.Evaluate(center)), Convert(face.ComputeNormal(center)));
    }

    private static MeshModel Convert(Mesh mesh)
    {
        var triangles = ConvertTriangles(mesh);

        return new MeshModel(triangles, ConvertNormals(mesh, triangles), triangles.ComputeArea());
    }

    private static SolidModel? Convert(Solid solid)
    {
        var faces = solid.Faces.Cast<Face>().Select(static face => face.Triangulate()).Where(static mesh => mesh is not null).Select(ConvertTriangles).ToList();
        var edges = solid.Edges.Cast<Edge>().Select(static edge => edge.Tessellate()).Where(static points => points is not null).Select(ConvertPoints).ToList();
        if (faces.Count == 0)
        {
            return null;
        }

        var box = solid.GetBoundingBox();
        var size = box.Max - box.Min;

        return new SolidModel(faces, edges, Convert(box.Transform.Origin), Math.Max(size.X, Math.Max(size.Y, size.Z)), RevitApiContext.Application.VertexTolerance * 3);
    }

    private static CurveModel? Convert(CurveLoop curveLoop)
    {
        var loop = CurveModel.CreateLoop(curveLoop.Select(static curve => ConvertPoints(curve.Tessellate())), curveLoop.IsOpen());

        return loop.Points.Length > 1 ? loop : null;
    }

    private static CurveModel? ConvertCurve(IList<XYZ> points)
    {
        return points.Count > 1 ? new CurveModel(ShapeKind.Curve, ConvertPoints(points)) : null;
    }

    private static TriangleMesh ConvertTriangles(Mesh mesh)
    {
        var indices = new int[mesh.NumTriangles * 3];
        for (var i = 0; i < mesh.NumTriangles; i++)
        {
            var triangle = mesh.get_Triangle(i);
            for (var corner = 0; corner < 3; corner++)
            {
                indices[i * 3 + corner] = (int)triangle.get_Index(corner);
            }
        }

        return new TriangleMesh(ConvertPoints(mesh.Vertices), indices);
    }

    private static ModelVector[] ConvertNormals(Mesh mesh, TriangleMesh triangles)
    {
        return mesh.DistributionOfNormals switch
        {
            DistributionOfNormals.AtEachPoint => ReadNormals(triangles.Vertices.Length),
            DistributionOfNormals.OnEachFacet => triangles.CreateVertexNormals(ReadNormals(triangles.TriangleCount)),
            _ => [..Enumerable.Repeat(Convert(mesh.GetNormal(0)), triangles.Vertices.Length)]
        };

        ModelVector[] ReadNormals(int count)
        {
            var normals = new ModelVector[count];
            for (var i = 0; i < count; i++)
            {
                normals[i] = Convert(mesh.GetNormal(i));
            }

            return normals;
        }
    }

    private static ModelVector[] ConvertPoints(IList<XYZ> points)
    {
        var vectors = new ModelVector[points.Count];
        var index = 0;

        foreach (var point in points)
        {
            vectors[index++] = Convert(point);
        }

        return vectors;
    }

    private static ModelVector Convert(XYZ point)
    {
        return new ModelVector(point.X, point.Y, point.Z);
    }
}
