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
///     Represents the triangles or the lines of a layer.
/// </summary>
/// <param name="Vertices">The points.</param>
/// <param name="Indices">The positions in <paramref name="Vertices" />, three for each triangle or two for each line.</param>
internal readonly record struct LayerGeometry(ModelVector[] Vertices, int[] Indices)
{
    /// <summary>
    ///     The largest number of the vertices in one buffer of Revit.
    /// </summary>
    /// <remarks>
    ///     The documentation of Revit measures an index buffer in short integers and doesn't state this number.
    ///     <see href="https://github.com/robDL89/Bilocus/blob/34b516d22d32fc442429fe8a989291f63a75eb91/DESIGN.md">A measurement in Revit</see> found that an index has 16 bits and that Revit draws a larger buffer incompletely without an exception.
    ///     <see href="https://github.com/mcneel/rhino.inside-revit/blob/d9ec91989aab3cf607c8a959a40d3f6a0d4500ac/src/RhinoInside.Revit/DirectContext3DServer.cs#L76">Rhino.Inside.Revit</see> splits its meshes at the same number.
    /// </remarks>
    public const int MaxVertexCount = ushort.MaxValue + 1;

    /// <summary>
    ///     Splits the geometry for the buffers of Revit.
    /// </summary>
    /// <param name="primitiveSize">The number of the vertices of one triangle or one line.</param>
    /// <returns>The same triangles or lines in the same order. Each geometry contains no more than <see cref="MaxVertexCount" /> vertices.</returns>
    public IEnumerable<LayerGeometry> Split(int primitiveSize)
    {
        return Vertices.Length <= MaxVertexCount ? [this] : Split(Vertices, Indices, primitiveSize);
    }

    private static IEnumerable<LayerGeometry> Split(ModelVector[] vertices, int[] indices, int primitiveSize)
    {
        var positions = new int[vertices.Length];
        var geometryNumbers = new int[vertices.Length];
        var geometryNumber = 1;
        var geometryVertices = new List<ModelVector>(MaxVertexCount);
        var geometryIndices = new List<int>();

        for (var i = 0; i < indices.Length; i += primitiveSize)
        {
            if (geometryVertices.Count + primitiveSize > MaxVertexCount)
            {
                yield return new LayerGeometry([..geometryVertices], [..geometryIndices]);

                geometryVertices.Clear();
                geometryIndices.Clear();
                geometryNumber++;
            }

            for (var j = i; j < i + primitiveSize; j++)
            {
                var vertex = indices[j];
                if (geometryNumbers[vertex] != geometryNumber)
                {
                    geometryNumbers[vertex] = geometryNumber;
                    positions[vertex] = geometryVertices.Count;
                    geometryVertices.Add(vertices[vertex]);
                }

                geometryIndices.Add(positions[vertex]);
            }
        }

        yield return new LayerGeometry([..geometryVertices], [..geometryIndices]);
    }
}
