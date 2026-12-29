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
///     Collects the vertices and the indices that Revit would copy to the graphics card.
/// </summary>
internal sealed class RenderingBufferStorage
{
    public VertexFormatBits FormatBits { get; set; }

    public int PrimitiveCount { get; set; }

    public int VertexBufferCount { get; set; }

    public int IndexBufferCount { get; set; }

    public VertexBuffer VertexBuffer { get; set; } = new(0);

    public IndexBuffer IndexBuffer { get; set; } = new(0);

    public VertexFormat? VertexFormat { get; set; }

    public void DisposeBuffers()
    {
    }
}

[Flags]
internal enum VertexFormatBits
{
    Position = 1
}

internal sealed record VertexFormat(VertexFormatBits Bits);

/// <summary>
///     Represents a vertex.
/// </summary>
internal sealed class VertexPosition(XYZ position)
{
    public XYZ Position => position;

    public static int GetSizeInFloats() => 3;
}

/// <summary>
///     Represents the vertices of a buffer.
/// </summary>
internal sealed class VertexBuffer(int size)
{
    public List<XYZ> Vertices { get; } = new(size / VertexPosition.GetSizeInFloats());

    public void Map(int mappedSize)
    {
    }

    public void Unmap()
    {
    }

    public VertexBuffer GetVertexStreamPosition() => this;

    public void AddVertex(VertexPosition vertex) => Vertices.Add(vertex.Position);
}

/// <summary>
///     Represents the triangles or the lines of a buffer.
/// </summary>
internal sealed class IndexBuffer(int size)
{
    public List<int> Indices { get; } = new(size / 2);

    public void Map(int mappedSize)
    {
    }

    public void Unmap()
    {
    }

    public IndexBuffer GetIndexStreamTriangle() => this;

    public IndexBuffer GetIndexStreamLine() => this;

    public void AddTriangle(IndexTriangle triangle)
    {
        Indices.Add(triangle.First);
        Indices.Add(triangle.Second);
        Indices.Add(triangle.Third);
    }

    public void AddLine(IndexLine line)
    {
        Indices.Add(line.Start);
        Indices.Add(line.End);
    }
}

internal sealed record IndexTriangle(int First, int Second, int Third)
{
    public static int GetSizeInShortInts() => 6;
}

internal sealed record IndexLine(int Start, int End)
{
    public static int GetSizeInShortInts() => 4;
}
