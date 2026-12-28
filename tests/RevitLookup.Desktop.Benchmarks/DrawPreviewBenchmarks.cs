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
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector.Details.Pictures;

namespace RevitLookup.Desktop.Benchmarks;

// BenchmarkDotNet v0.15.8, Linux CachyOS
// AMD Ryzen 9 9950X3D 0.62GHz, 1 CPU, 32 logical and 16 physical cores
// .NET SDK 11.0.101
//   [Host] : .NET 11.0.1 (11.0.1, 11.0.126.57004), X64 RyuJIT x86-64-v4
//
// Job=InProcess  Toolchain=InProcessEmitToolchain
// Other programs used the processor during the measurement
//
// | Method | Kind        | Mean     | Error     | StdDev    | Gen0    | Gen1    | Gen2    | Allocated |
// |------- |------------ |---------:|----------:|----------:|--------:|--------:|--------:|----------:|
// | Draw   | BoundingBox | 3.229 ms | 0.0645 ms | 0.1494 ms | 35.1563 | 35.1563 | 35.1563 |  64.61 KB |
// | Draw   | Face        | 2.910 ms | 0.0566 ms | 0.0829 ms | 39.0625 | 39.0625 | 39.0625 |  60.21 KB |
// | Draw   | Mesh        | 3.431 ms | 0.0521 ms | 0.0462 ms | 31.2500 | 31.2500 | 31.2500 |  144.5 KB |
// | Draw   | Solid       | 3.128 ms | 0.0777 ms | 0.2290 ms | 39.0625 | 39.0625 | 39.0625 |  51.52 KB |
// | Draw   | Curve       | 2.689 ms | 0.0529 ms | 0.1020 ms | 39.0625 | 39.0625 | 39.0625 |  32.34 KB |
// | Draw   | CurveLoop   | 2.868 ms | 0.0571 ms | 0.1545 ms | 39.0625 | 39.0625 | 39.0625 |   34.5 KB |
// | Draw   | Point       | 2.918 ms | 0.0580 ms | 0.1344 ms | 35.1563 | 35.1563 | 35.1563 |   63.6 KB |
//
// A frame of 60 Hz has 16.7 ms, and the slowest drawing takes 21 % of it

/// <summary>
///     Measures the time from a new value of a slider to the drawing of the preview in the settings.
/// </summary>
/// <remarks>The size of the drawing is the size in a window with a width of 1200 pixels.</remarks>
[InProcess]
[MemoryDiagnoser]
public class DrawPreviewBenchmarks
{
    private static readonly PixelSize Size = new(708, 200);

    private ShapeDefinition _definition = null!;
    private ShapeSettings _settings = null!;
    private RenderTargetBitmap _bitmap = null!;

    /// <summary>
    ///     Gets the names of the kinds.
    /// </summary>
    public static IEnumerable<ShapeKind> Kinds => ShapeDefinition.All.Select(static definition => definition.Kind);

    /// <summary>
    ///     Gets or sets the kind of the geometry.
    /// </summary>
    [ParamsSource(nameof(Kinds))]
    public ShapeKind Kind { get; set; }

    /// <summary>
    ///     Creates the settings with the largest sizes, for which a drawing has the most lines and pixels.
    /// </summary>
    [GlobalSetup]
    public void CreateSettings()
    {
        // Each kind runs in the same process
        if (Application.Current is null)
        {
            AppBuilder.Configure<Application>().UseSkia().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
        }

        _bitmap = new RenderTargetBitmap(Size);
        _definition = ShapeDefinition.All.Single(definition => definition.Kind == Kind);
        _settings = _definition.Sizes.Where(static size => size.Name != SizeDefinition.Transparency.Name).Aggregate(new ShapeSettings(), static (settings, size) => size.Write(settings, size.Maximum));
    }

    /// <summary>
    ///     Creates the preview and draws it.
    /// </summary>
    /// <returns>The drawing.</returns>
    [Benchmark]
    public RenderTargetBitmap Draw()
    {
        var drawing = new ShapeDrawing { Picture = _definition.CreatePreview(_settings), ShapeStyle = _definition.CreateStyle(_settings) };
        drawing.Measure(Size.ToSize(1));
        drawing.Arrange(new Rect(Size.ToSize(1)));
        _bitmap.Render(drawing);

        return _bitmap;
    }
}
