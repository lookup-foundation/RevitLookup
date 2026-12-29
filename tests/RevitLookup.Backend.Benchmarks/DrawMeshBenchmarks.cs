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
using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Backend.Tests.Geometry.Released;
using DistributionOfNormals = RevitLookup.Backend.Tests.Geometry.Released.DistributionOfNormals;
using IndexBuffer = RevitLookup.Backend.Tests.Geometry.Released.IndexBuffer;
using IndexLine = RevitLookup.Backend.Tests.Geometry.Released.IndexLine;
using IndexTriangle = RevitLookup.Backend.Tests.Geometry.Released.IndexTriangle;
using Mesh = RevitLookup.Backend.Tests.Geometry.Released.Mesh;
using VertexBuffer = RevitLookup.Backend.Tests.Geometry.Released.VertexBuffer;
using VertexPosition = RevitLookup.Backend.Tests.Geometry.Released.VertexPosition;
using XYZ = RevitLookup.Backend.Tests.Geometry.Released.XYZ;

namespace RevitLookup.Backend.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 4.98GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
// Other programs used the processor during the measurement
//
// | Method       | TriangleCount | Mean         | Error       | StdDev      | Ratio | RatioSD | Gen0      | Gen1      | Gen2      | Allocated | Alloc Ratio |
// |------------- |-------------- |-------------:|------------:|------------:|------:|--------:|----------:|----------:|----------:|----------:|------------:|
// | DrawReleased | 1800          |     284.2 us |     4.80 us |     4.25 us |  1.00 |    0.02 |   58.5938 |   29.2969 |   29.2969 |   1.77 MB |        1.00 |
// | Draw         | 1800          |     302.4 us |     6.69 us |    19.73 us |  1.06 |    0.07 |   87.8906 |   87.8906 |   87.8906 |   1.31 MB |        0.74 |
// |              |               |              |             |             |       |         |           |           |           |           |             |
// | DrawReleased | 320000        | 174,764.6 us | 3,314.53 us | 4,753.60 us |  1.00 |    0.04 | 7000.0000 | 5000.0000 | 1333.3333 | 305.92 MB |        1.00 |
// | Draw         | 320000        | 119,540.6 us | 3,089.28 us | 8,962.56 us |  0.68 |    0.05 | 5800.0000 | 5200.0000 | 2600.0000 | 330.02 MB |        1.08 |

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
            foreach (var (vertices, indices) in layer.CreateGeometry().Split(layer.PrimitiveSize))
            {
                FillVertices(vertices);
                FillIndices(indices, layer.IsSurface);
                bufferCount++;
            }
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
