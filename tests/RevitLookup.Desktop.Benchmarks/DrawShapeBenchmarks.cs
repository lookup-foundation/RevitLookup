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

using Avalonia;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using BenchmarkDotNet.Attributes;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector.Details.Pictures;

namespace RevitLookup.Desktop.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 5.30GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
// Other programs used the processor during the measurement
//
// | Method | TriangleCount | Mean      | Error     | StdDev    | Gen0      | Gen1      | Gen2     | Allocated |
// |------- |-------------- |----------:|----------:|----------:|----------:|----------:|---------:|----------:|
// | Draw   | 5000          |  4.877 ms | 0.0474 ms | 0.0444 ms |  140.6250 |   46.8750 |  15.6250 |    6.4 MB |
// | Draw   | 100000        | 60.648 ms | 1.1790 ms | 1.0451 ms | 2777.7778 | 1111.1111 | 444.4444 | 126.01 MB |

/// <summary>
///     Measures the time from the data of a mesh to its drawing in the details.
/// </summary>
/// <remarks>The add-in sends 5,000 triangles at most.</remarks>
[InProcess]
[MemoryDiagnoser]
public class DrawShapeBenchmarks
{
    private static readonly PixelSize Size = new(256, 190);

    private ShapePreview _preview = null!;
    private ShapeStyle _style = null!;
    private RenderTargetBitmap _bitmap = null!;

    /// <summary>
    ///     Gets or sets the number of the triangles.
    /// </summary>
    [Params(5_000, 100_000)]
    public int TriangleCount { get; set; }

    /// <summary>
    ///     Creates a surface with hills.
    /// </summary>
    [GlobalSetup]
    public void CreateMesh()
    {
        // Each number of triangles runs in the same process
        if (Application.Current is null)
        {
            AppBuilder.Configure<Application>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
        }

        var cellCount = (int)Math.Round(Math.Sqrt(TriangleCount / 2d));
        var rowLength = cellCount + 1;
        var definition = ShapeDefinition.All.Single(static definition => definition.Kind is ShapeKind.Mesh);

        _bitmap = new RenderTargetBitmap(Size);
        _style = definition.CreateStyle(new ShapeSettings());
        _preview = definition.Sample with
        {
            Points = Enumerable.Range(0, rowLength * rowLength).Select(index => CreatePoint(index % rowLength / (double)cellCount, index / rowLength / (double)cellCount)).ToArray(),
            Triangles = Enumerable.Range(0, cellCount * cellCount).Select(cell => cell / cellCount * rowLength + cell % cellCount).SelectMany(corner => new[] { corner, corner + 1, corner + rowLength + 1, corner, corner + rowLength + 1, corner + rowLength }).ToArray()
        };
    }

    /// <summary>
    ///     Creates the picture and draws it.
    /// </summary>
    /// <returns>The drawing.</returns>
    [Benchmark]
    public RenderTargetBitmap Draw()
    {
        var drawing = new ShapeDrawing { Picture = ShapePicture.Create(_preview), ShapeStyle = _style };
        drawing.Measure(Size.ToSize(1));
        drawing.Arrange(new Rect(Size.ToSize(1)));
        _bitmap.Render(drawing);

        return _bitmap;
    }

    private static ShapePoint CreatePoint(double x, double y)
    {
        return new ShapePoint { XMillimeters = x * 10_000, YMillimeters = y * 10_000, ZMillimeters = Math.Sin(x * Math.Tau) * Math.Cos(y * Math.Tau) * 1_500 };
    }
}
