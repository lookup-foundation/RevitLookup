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
using Avalonia.Media;
using Avalonia.Media.Imaging;
using BenchmarkDotNet.Attributes;
using RevitLookup.Desktop.Inspector.Details.Pictures;

namespace RevitLookup.Desktop.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 5.05GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
// Other programs used the processor during the measurement
//
// | Method        | Mean      | Error    | StdDev    | Median    | Gen0   | Gen1   | Gen2   | Allocated |
// |-------------- |----------:|---------:|----------:|----------:|-------:|-------:|-------:|----------:|
// | DrawDirection |  64.68 us | 0.970 us |  0.908 us |  64.67 us | 0.7324 | 0.6104 | 0.2441 |  38.74 KB |
// | DrawPoint     | 115.96 us | 4.674 us | 12.314 us | 110.13 us | 1.3428 | 1.2207 | 0.6104 |  61.02 KB |
//
// A frame of 60 Hz has 16.7 ms, and the slower drawing takes 0.7 % of it

/// <summary>
///     Measures the time from the selection of a vector to its drawing in the details.
/// </summary>
/// <remarks>The size of the drawing is the size in a window with a width of 1200 pixels.</remarks>
[InProcess]
[MemoryDiagnoser]
public class DrawVectorBenchmarks
{
    private static readonly PixelSize Size = new(276, 158);

    private RenderTargetBitmap _bitmap = null!;

    /// <summary>
    ///     Creates the image for the drawings.
    /// </summary>
    [GlobalSetup]
    public void CreateBitmap()
    {
        // Each method runs in the same process
        if (Application.Current is null)
        {
            AppBuilder.Configure<Application>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
        }

        _bitmap = new RenderTargetBitmap(Size);
    }

    /// <summary>
    ///     Draws a unit vector.
    /// </summary>
    /// <returns>The drawing.</returns>
    [Benchmark]
    public RenderTargetBitmap DrawDirection()
    {
        return Draw(new DirectionDrawing { Picture = new DirectionPicture { X = 0.48, Y = 0.6, Z = 0.64 } });
    }

    /// <summary>
    ///     Draws a point with three negative coordinates, which has the most lines.
    /// </summary>
    /// <returns>The drawing.</returns>
    [Benchmark]
    public RenderTargetBitmap DrawPoint()
    {
        return Draw(new PointDrawing
        {
            Picture = new PointPicture { X = new PointCoordinate(-95.14, "-29000 mm"), Y = new PointCoordinate(-66.62, "-20304.57 mm"), Z = new PointCoordinate(-0.82, "-250 mm") }
        });
    }

    private RenderTargetBitmap Draw(PictureDrawing drawing)
    {
        drawing.AccentBrush = Brushes.Blue;
        drawing.LabelBrush = Brushes.Black;
        drawing.Measure(Size.ToSize(1));
        drawing.Arrange(new Rect(Size.ToSize(1)));
        _bitmap.Render(drawing);

        return _bitmap;
    }
}
