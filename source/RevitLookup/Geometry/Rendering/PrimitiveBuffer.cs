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

using Autodesk.Revit.DB.DirectContext3D;
using RevitLookup.Backend.Geometry.Shapes;

namespace RevitLookup.Geometry.Rendering;

/// <summary>
///     Represents triangles or lines in the memory of the graphics card.
/// </summary>
/// <param name="isSurface"><see langword="true" /> if the buffer consists of triangles; <see langword="false" /> if it consists of lines.</param>
internal sealed class PrimitiveBuffer(bool isSurface) : IDisposable
{
    private IndexBuffer? _indexBuffer;
    private int _indexCount;
    private int _primitiveCount;
    private VertexBuffer? _vertexBuffer;
    private int _vertexCount;

    /// <summary>
    ///     Gets a value indicating whether Revit can draw the buffer.
    /// </summary>
    public bool IsValid => _vertexBuffer?.IsValid() is true && _indexBuffer?.IsValid() is true;

    /// <summary>
    ///     Writes the vertices to the memory of the graphics card.
    /// </summary>
    /// <param name="geometry">The triangles or the lines.</param>
    public void Write(LayerGeometry geometry)
    {
        WriteVertices(geometry.Vertices);
        WriteIndices(geometry.Indices);
    }

    /// <summary>
    ///     Draws the buffer in the current view.
    /// </summary>
    /// <param name="format">The format of a vertex.</param>
    /// <param name="effect">The color.</param>
    public void Draw(VertexFormat format, EffectInstance effect)
    {
        DrawContext.FlushBuffer(_vertexBuffer, _vertexCount, _indexBuffer, _indexCount, format, effect, isSurface ? PrimitiveType.TriangleList : PrimitiveType.LineList, 0, _primitiveCount);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _vertexBuffer?.Dispose();
        _vertexBuffer = null;
        _indexBuffer?.Dispose();
        _indexBuffer = null;
    }

    private void WriteVertices(ModelVector[] vertices)
    {
        var size = vertices.Length * VertexPosition.GetSizeInFloats();
        _vertexCount = vertices.Length;
        _vertexBuffer = new VertexBuffer(size);
        _vertexBuffer.Map(size);

        var stream = _vertexBuffer.GetVertexStreamPosition();
        foreach (var vertex in vertices)
        {
            stream.AddVertex(new VertexPosition(new XYZ(vertex.X, vertex.Y, vertex.Z)));
        }

        _vertexBuffer.Unmap();
    }

    private void WriteIndices(int[] indices)
    {
        _primitiveCount = indices.Length / (isSurface ? 3 : 2);
        _indexCount = _primitiveCount * (isSurface ? IndexTriangle.GetSizeInShortInts() : IndexLine.GetSizeInShortInts());
        _indexBuffer = new IndexBuffer(_indexCount);
        _indexBuffer.Map(_indexCount);

        if (isSurface)
        {
            var stream = _indexBuffer.GetIndexStreamTriangle();
            for (var i = 0; i < indices.Length; i += 3)
            {
                stream.AddTriangle(new IndexTriangle(indices[i], indices[i + 1], indices[i + 2]));
            }
        }
        else
        {
            var stream = _indexBuffer.GetIndexStreamLine();
            for (var i = 0; i < indices.Length; i += 2)
            {
                stream.AddLine(new IndexLine(indices[i], indices[i + 1]));
            }
        }

        _indexBuffer.Unmap();
    }
}
