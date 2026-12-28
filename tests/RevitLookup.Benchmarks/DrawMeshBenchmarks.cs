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

using BenchmarkDotNet.Attributes;
using RevitLookup.Geometry.Shapes;
using RevitLookup.Tests.Geometry.Released;
using DistributionOfNormals = RevitLookup.Tests.Geometry.Released.DistributionOfNormals;
using IndexBuffer = RevitLookup.Tests.Geometry.Released.IndexBuffer;
using IndexLine = RevitLookup.Tests.Geometry.Released.IndexLine;
using IndexTriangle = RevitLookup.Tests.Geometry.Released.IndexTriangle;
using Mesh = RevitLookup.Tests.Geometry.Released.Mesh;
using VertexBuffer = RevitLookup.Tests.Geometry.Released.VertexBuffer;
using VertexPosition = RevitLookup.Tests.Geometry.Released.VertexPosition;
using XYZ = RevitLookup.Tests.Geometry.Released.XYZ;

namespace RevitLookup.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
//
// | Method       | TriangleCount | Mean         | Error       | StdDev      | Ratio | RatioSD | Gen0      | Gen1      | Gen2      | Allocated | Alloc Ratio |
// |------------- |-------------- |-------------:|------------:|------------:|------:|--------:|----------:|----------:|----------:|----------:|------------:|
// | DrawReleased | 1800          |     241.5 us |     2.72 us |     2.27 us |  1.00 |    0.01 |   58.5938 |   29.2969 |   29.2969 |   1.77 MB |        1.00 |
// | Draw         | 1800          |     225.0 us |     4.47 us |     9.13 us |  0.93 |    0.04 |   88.1348 |   88.1348 |   88.1348 |   1.31 MB |        0.74 |
// |              |               |              |             |             |       |         |           |           |           |           |             |
// | DrawReleased | 320000        | 149,216.2 us | 1,983.45 us | 1,855.32 us |  1.00 |    0.02 | 7500.0000 | 5750.0000 | 1750.0000 | 305.92 MB |        1.00 |
// | Draw         | 320000        |  74,364.9 us |   991.97 us |   927.89 us |  0.50 |    0.01 | 4571.4286 | 4000.0000 | 1714.2857 | 225.27 MB |        0.74 |

/// <summary>
///     Measures the time that a new size of a mesh takes in the drawing of a view.
/// </summary>
/// <remarks>The buffers are lists in the memory of the process. The calls of Revit that create a buffer aren't part of the time.</remarks>
[InProcess]
[MemoryDiagnoser]
public class DrawMeshBenchmarks
{
    private const double Extrusion = 0.5;

    private Mesh _mesh = null!;
    private MeshModel _model = null!;

    /// <summary>
    ///     Gets or sets the number of the triangles.
    /// </summary>
    [Params(1_800, 320_000)]
    public int TriangleCount { get; set; }

    /// <summary>
    ///     Creates the mesh.
    /// </summary>
    [GlobalSetup]
    public void CreateMesh()
    {
        _mesh = SampleShapes.CreateSurface((int)Math.Sqrt(TriangleCount / 2d), size: 40, DistributionOfNormals.AtEachPoint);

        var triangles = _mesh.ToModel();
        _model = new MeshModel(triangles, _mesh.GetVertexNormals(triangles), triangles.ComputeArea());
    }

    /// <summary>
    ///     Fills the buffers with the code of RevitLookup 2027.0.4.
    /// </summary>
    /// <returns>The number of the buffers.</returns>
    [Benchmark(Baseline = true)]
    public int DrawReleased()
    {
        return ReleasedServers.MapMesh(_mesh, Extrusion).Values.Sum(static buffers => buffers.Length);
    }

    /// <summary>
    ///     Fills the buffers of the layers.
    /// </summary>
    /// <returns>The number of the buffers.</returns>
    [Benchmark]
    public int Draw()
    {
        var drawing = ShapeDrawing.Create(_model, new ShapeSizes(Extrusion, Diameter: 0, AxisLength: 0, Scale: 1));
        var bufferCount = 0;

        foreach (var layer in drawing.Layers)
        {
            var (vertices, indices) = layer.CreateGeometry();
            FillVertices(vertices);
            FillIndices(indices, layer.IsSurface);
            bufferCount++;
        }

        return bufferCount;
    }

    private static void FillVertices(ModelVector[] vertices)
    {
        var stream = new VertexBuffer(vertices.Length * VertexPosition.GetSizeInFloats());
        foreach (var vertex in vertices)
        {
            stream.AddVertex(new VertexPosition(new XYZ(vertex.X, vertex.Y, vertex.Z)));
        }
    }

    private static void FillIndices(int[] indices, bool isSurface)
    {
        var stream = new IndexBuffer(indices.Length * 2);
        if (isSurface)
        {
            for (var i = 0; i < indices.Length; i += 3)
            {
                stream.AddTriangle(new IndexTriangle(indices[i], indices[i + 1], indices[i + 2]));
            }
        }
        else
        {
            for (var i = 0; i < indices.Length; i += 2)
            {
                stream.AddLine(new IndexLine(indices[i], indices[i + 1]));
            }
        }
    }
}
