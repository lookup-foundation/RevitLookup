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
///     Creates the geometry of the comparison with the released version.
/// </summary>
internal static class SampleShapes
{
    /// <summary>
    ///     Creates a waved surface.
    /// </summary>
    /// <param name="cellCount">The number of the cells along each side. A cell consists of two triangles.</param>
    /// <param name="size">The length of a side in feet.</param>
    /// <param name="distribution">The distribution of the normals.</param>
    /// <returns>The mesh.</returns>
    public static Mesh CreateSurface(int cellCount, double size, DistributionOfNormals distribution)
    {
        var rowLength = cellCount + 1;
        var vertices = new XYZ[rowLength * rowLength];
        var indices = new int[cellCount * cellCount * 6];
        var step = size / cellCount;

        for (var i = 0; i < vertices.Length; i++)
        {
            var (x, y) = (i % rowLength * step, i / rowLength * step);
            vertices[i] = new XYZ(12 + x, y - 7, 3 + size * 0.1 * Math.Sin(x / size * 5) * Math.Cos(y / size * 3));
        }

        var index = 0;
        for (var row = 0; row < cellCount; row++)
        {
            for (var column = 0; column < cellCount; column++)
            {
                var corner = row * rowLength + column;
                indices[index++] = corner;
                indices[index++] = corner + 1;
                indices[index++] = corner + rowLength + 1;
                indices[index++] = corner + rowLength + 1;
                indices[index++] = corner + rowLength;
                indices[index++] = corner;
            }
        }

        var triangleNormals = Enumerable.Range(0, indices.Length / 3).Select(triangle => GetNormal(vertices, indices, triangle)).ToArray();
        var normals = distribution switch
        {
            DistributionOfNormals.AtEachPoint => vertices.Select(vertex => new XYZ(Math.Sin(vertex.X), Math.Cos(vertex.Y), 2).Normalize()).ToArray(),
            DistributionOfNormals.OnEachFacet => triangleNormals,
            _ => [triangleNormals[0]]
        };

        return new Mesh(vertices, indices, normals, distribution);
    }

    /// <summary>
    ///     Creates a box with the triangles of its faces.
    /// </summary>
    /// <param name="min">The first corner.</param>
    /// <param name="max">The opposite corner.</param>
    /// <returns>The solid.</returns>
    public static Solid CreateBox(XYZ min, XYZ max)
    {
        XYZ[] corners =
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
        int[][] faces = [[0, 3, 2, 1], [4, 5, 6, 7], [0, 1, 5, 4], [1, 2, 6, 5], [2, 3, 7, 6], [3, 0, 4, 7]];
        int[][] edges = [[0, 1], [1, 2], [2, 3], [3, 0], [4, 5], [5, 6], [6, 7], [7, 4], [0, 4], [1, 5], [2, 6], [3, 7]];

        return new Solid(
            [..faces.Select(face => new Mesh([..face.Select(corner => corners[corner])], [0, 1, 2, 2, 3, 0], [XYZ.BasisZ], DistributionOfNormals.OnePerFace))],
            [..edges.Select(edge => edge.Select(corner => corners[corner]).ToArray())]);
    }

    /// <summary>
    ///     Creates the points of an arc in a tilted plane.
    /// </summary>
    /// <param name="pointCount">The number of the points.</param>
    /// <param name="radius">The radius in feet.</param>
    /// <returns>The points.</returns>
    public static XYZ[] CreateArc(int pointCount, double radius)
    {
        return [..Enumerable.Range(0, pointCount).Select(index => index * Math.PI * 1.5 / (pointCount - 1)).Select(angle => new XYZ(radius * Math.Cos(angle), radius * Math.Sin(angle), radius * Math.Sin(angle) * 0.5 - 2))];
    }

    private static XYZ GetNormal(XYZ[] vertices, int[] indices, int triangle)
    {
        var corner = vertices[indices[triangle * 3]];

        return (vertices[indices[triangle * 3 + 1]] - corner).CrossProduct(vertices[indices[triangle * 3 + 2]] - corner).Normalize();
    }
}
