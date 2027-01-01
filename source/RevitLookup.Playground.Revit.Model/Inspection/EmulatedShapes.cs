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
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Inspection;

/// <summary>
///     Copies the geometry of the emulated Revit.
/// </summary>
internal static class EmulatedShapes
{
    /// <summary>
    ///     Copies the geometry of an object.
    /// </summary>
    /// <param name="shape">The object in the drawing.</param>
    /// <returns>The copy, or <see langword="null" /> if the object is another drawing.</returns>
    public static ShapeModel? Read(object? shape)
    {
        return shape switch
        {
            BoundingBoxXYZ { m_proxy: var box } => ReadBox(box),
            Solid { m_proxy.Solid: var solid } => ReadSolid(solid),
            Face { m_proxy.Face: var face } => ReadFace(face),
            Mesh { m_proxy: var face } => ReadMesh(face),
            Curve { m_proxy.Curve: var curve } => new CurveModel(ShapeKind.Curve, ReadPoints(curve.Points)),
            Edge { m_proxy.Curve: var curve } => new CurveModel(ShapeKind.Curve, ReadPoints(curve.Points)),
            CurveLoop { m_proxy: var curves } => CurveModel.CreateLoop(curves.Select(static curve => ReadPoints(curve.Points)), isOpen: false),
            XYZ point => new PointModel(ConvertVector(point)),
            _ => null
        };
    }

    /// <summary>
    ///     Copies the box around an element.
    /// </summary>
    /// <param name="box">The box.</param>
    /// <returns>The copy.</returns>
    public static BoxModel ReadBox(ElementBox box)
    {
        return new BoxModel(ReadPoint(box.Minimum), ReadPoint(box.Maximum), GeometryConverter.ShortCurveTolerance);
    }

    private static SolidModel ReadSolid(SampleSolid solid)
    {
        var box = solid.Box;
        var size = GeometryConverter.ToFeet(Math.Max(box.Size.X, Math.Max(box.Size.Y, box.Size.Z)));

        return new SolidModel([..solid.Faces.Select(ReadTriangles)], [..solid.Edges.Select(static edge => ReadPoints(edge.Points))], ReadPoint(box.Center), size, GeometryConverter.VertexTolerance * 3);
    }

    private static FaceModel ReadFace(SolidFace face)
    {
        var center = face.Loops[0][0].Start + face.XVector * (face.Loops[0][0].Length / 2) + face.YVector * (face.Loops[0][1].Length / 2);

        return new FaceModel(ReadTriangles(face), ReadNormals(face), GeometryConverter.ToSquareFeet(face.Area), ReadPoint(center), ConvertVector(GeometryConverter.CreateDirection(face.Normal)));
    }

    private static MeshModel ReadMesh(SolidFace face)
    {
        return new MeshModel(ReadTriangles(face), ReadNormals(face), GeometryConverter.ToSquareFeet(face.Area));
    }

    private static TriangleMesh ReadTriangles(SolidFace face)
    {
        return new TriangleMesh(ReadPoints(face.Triangles), [..Enumerable.Range(0, face.Triangles.Count)]);
    }

    private static ModelVector[] ReadNormals(SolidFace face)
    {
        return [..Enumerable.Repeat(ConvertVector(GeometryConverter.CreateDirection(face.Normal)), face.Triangles.Count)];
    }

    private static ModelVector[] ReadPoints(IReadOnlyList<SpacePoint> points)
    {
        return [..points.Select(ReadPoint)];
    }

    private static ModelVector ReadPoint(SpacePoint point)
    {
        return ConvertVector(GeometryConverter.CreatePoint(point));
    }

    private static ModelVector ConvertVector(XYZ vector)
    {
        return new ModelVector(vector.X, vector.Y, vector.Z);
    }
}
