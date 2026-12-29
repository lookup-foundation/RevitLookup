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

namespace RevitLookup.Backend.Tests.Geometry.Released;

/// <summary>
///     Represents a point or a direction with the members of the class in the Revit API.
/// </summary>
internal sealed class XYZ(double x, double y, double z)
{
    public static XYZ Zero { get; } = new(0, 0, 0);

    public static XYZ BasisX { get; } = new(1, 0, 0);

    public static XYZ BasisY { get; } = new(0, 1, 0);

    public static XYZ BasisZ { get; } = new(0, 0, 1);

    public double X => x;

    public double Y => y;

    public double Z => z;

    public static XYZ operator +(XYZ left, XYZ right) => new(left.X + right.X, left.Y + right.Y, left.Z + right.Z);

    public static XYZ operator -(XYZ left, XYZ right) => new(left.X - right.X, left.Y - right.Y, left.Z - right.Z);

    public static XYZ operator -(XYZ vector) => new(-vector.X, -vector.Y, -vector.Z);

    public static XYZ operator *(XYZ vector, double factor) => new(vector.X * factor, vector.Y * factor, vector.Z * factor);

    public static XYZ operator /(XYZ vector, double divisor) => new(vector.X / divisor, vector.Y / divisor, vector.Z / divisor);

    public double GetLength() => Math.Sqrt(X * X + Y * Y + Z * Z);

    public bool IsZeroLength() => GetLength() < 1e-9;

    public bool IsAlmostEqualTo(XYZ other) => (this - other).IsZeroLength();

    public XYZ Multiply(double factor) => this * factor;

    public XYZ Normalize() => IsZeroLength() ? Zero : this / GetLength();

    public XYZ CrossProduct(XYZ other) => new(Y * other.Z - Z * other.Y, Z * other.X - X * other.Z, X * other.Y - Y * other.X);
}

/// <summary>
///     Contains the comparison of numbers with the tolerance of the Revit API.
/// </summary>
internal static class DoubleExtensions
{
    extension(double value)
    {
        public bool IsAlmostEqual(double other) => Math.Abs(value - other) < 1e-9;
    }
}

/// <summary>
///     Represents a uniform scale with a move.
/// </summary>
internal sealed class Transform(double scale, XYZ origin)
{
    public static Transform Identity { get; } = new(1, XYZ.Zero);

    public XYZ Origin => origin;

    public static Transform CreateTranslation(XYZ vector) => new(1, vector);

    public Transform ScaleBasis(double factor) => new(scale * factor, origin);

    public Transform Multiply(Transform other) => new(scale * other.ScaleFactor, OfPoint(other.Origin));

    public XYZ OfPoint(XYZ point) => origin + point * scale;

    private double ScaleFactor => scale;
}

/// <summary>
///     Represents a box.
/// </summary>
internal sealed class BoundingBoxXYZ
{
    public required XYZ Min { get; init; }

    public required XYZ Max { get; init; }

    public Transform Transform { get; init; } = Transform.Identity;
}

/// <summary>
///     Determines the vertices or the triangles that have a separate normal.
/// </summary>
internal enum DistributionOfNormals
{
    AtEachPoint,
    OnePerFace,
    OnEachFacet
}

/// <summary>
///     Represents a mesh.
/// </summary>
internal sealed class Mesh(XYZ[] vertices, int[] indices, XYZ[] normals, DistributionOfNormals distribution)
{
    public IList<XYZ> Vertices => vertices;

    public int NumTriangles => indices.Length / 3;

    public DistributionOfNormals DistributionOfNormals => distribution;

    public XYZ GetNormal(int index) => normals[index];

    public MeshTriangle get_Triangle(int index) => new(vertices, indices, index * 3);
}

/// <summary>
///     Represents a triangle of a mesh.
/// </summary>
internal sealed class MeshTriangle(XYZ[] vertices, int[] indices, int start)
{
    public uint get_Index(int corner) => (uint)indices[start + corner];

    public XYZ get_Vertex(int corner) => vertices[indices[start + corner]];
}

/// <summary>
///     Represents a solid as the meshes of its faces and the points of its edges.
/// </summary>
internal sealed class Solid(IReadOnlyList<Mesh> faces, IReadOnlyList<IList<XYZ>> edges)
{
    public IReadOnlyList<Mesh> Faces => faces;

    public IReadOnlyList<IList<XYZ>> Edges => edges;

    /// <summary>
    ///     Returns the box around the solid. As in the Revit API, the corners are relative to the center.
    /// </summary>
    public BoundingBoxXYZ GetBoundingBox()
    {
        var vertices = faces.SelectMany(static face => face.Vertices).ToArray();
        var min = new XYZ(vertices.Min(static vertex => vertex.X), vertices.Min(static vertex => vertex.Y), vertices.Min(static vertex => vertex.Z));
        var max = new XYZ(vertices.Max(static vertex => vertex.X), vertices.Max(static vertex => vertex.Y), vertices.Max(static vertex => vertex.Z));
        var center = (min + max) / 2;

        return new BoundingBoxXYZ { Min = min - center, Max = max - center, Transform = Transform.CreateTranslation(center) };
    }
}

/// <summary>
///     Contains the change of a solid.
/// </summary>
internal static class SolidUtils
{
    public static Solid CreateTransformed(Solid solid, Transform transform)
    {
        return new Solid(
            [..solid.Faces.Select(face => new Mesh([..face.Vertices.Select(transform.OfPoint)], GetIndices(face), [XYZ.Zero], DistributionOfNormals.OnePerFace))],
            [..solid.Edges.Select(edge => edge.Select(transform.OfPoint).ToArray())]);
    }

    private static int[] GetIndices(Mesh mesh)
    {
        return [..Enumerable.Range(0, mesh.NumTriangles).Select(mesh.get_Triangle).SelectMany(static triangle => new[] { (int)triangle.get_Index(0), (int)triangle.get_Index(1), (int)triangle.get_Index(2) })];
    }
}

/// <summary>
///     Contains the tolerances of Revit.
/// </summary>
internal static class RevitApiContext
{
    public static RevitTolerances Application { get; } = new();
}

/// <summary>
///     Represents the tolerances of Revit in feet.
/// </summary>
internal sealed class RevitTolerances
{
    public double VertexTolerance => 0.0005233832795;

    public double ShortCurveTolerance => 0.00256026455729167;
}
