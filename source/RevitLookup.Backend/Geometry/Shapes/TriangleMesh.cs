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

namespace RevitLookup.Backend.Geometry.Shapes;

/// <summary>
///     Represents the triangles of a surface.
/// </summary>
/// <param name="vertices">The corners of the triangles.</param>
/// <param name="indices">The positions in <paramref name="vertices" />, three for each triangle.</param>
internal sealed class TriangleMesh(ModelVector[] vertices, int[] indices)
{
    /// <summary>
    ///     Gets the corners of the triangles.
    /// </summary>
    public ModelVector[] Vertices => vertices;

    /// <summary>
    ///     Gets the positions in <see cref="Vertices" />, three for each triangle.
    /// </summary>
    public int[] Indices => indices;

    /// <summary>
    ///     Gets the number of the triangles.
    /// </summary>
    public int TriangleCount => indices.Length / 3;

    /// <summary>
    ///     Returns the sum of the areas of the triangles.
    /// </summary>
    /// <returns>The area in square feet.</returns>
    public double ComputeArea()
    {
        var area = 0d;

        for (var i = 0; i < indices.Length; i += 3)
        {
            var corner = vertices[indices[i]];
            area += (vertices[indices[i + 1]] - corner).Cross(vertices[indices[i + 2]] - corner).Length / 2;
        }

        return area;
    }

    /// <summary>
    ///     Finds the normal at each vertex from the normals of the triangles.
    /// </summary>
    /// <param name="triangleNormals">The normal of each triangle.</param>
    /// <returns>The normals. A vertex of several triangles has the normal of the first one, and a vertex without a triangle has no direction.</returns>
    public ModelVector[] CreateVertexNormals(ModelVector[] triangleNormals)
    {
        var normals = new ModelVector[vertices.Length];

        // The first triangle writes its normal last
        for (var i = indices.Length - 1; i >= 0; i--)
        {
            normals[indices[i]] = triangleNormals[i / 3];
        }

        return normals;
    }
}
