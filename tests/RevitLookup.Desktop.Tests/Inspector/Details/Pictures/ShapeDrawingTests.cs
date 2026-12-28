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

using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Details.Pictures;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ShapeDrawingTests
{
    private const string Red = "#FF0000";

    [Test]
    [MethodDataSource(nameof(ReadParts))]
    public async Task Render_Part_HasColorOfStyleWhileVisible(ShapeKind kind, ShapePart part)
    {
        // Arrange
        var definition = ShapeDefinition.All.Single(definition => definition.Kind == kind);

        // Act
        var visibleCount = CountPixels(definition, new PartSettings { Part = part, Color = Red });
        var hiddenCount = CountPixels(definition, new PartSettings { Part = part, Color = Red, IsVisible = false });

        // Assert
        await Assert.That(visibleCount).IsGreaterThan(0);
        await Assert.That(hiddenCount).IsEqualTo(0);
    }

    [Test]
    public async Task Render_CompleteTransparency_ShowsOnlyLines()
    {
        // Arrange
        var definition = ShapeDefinition.All.Single(static definition => definition.Kind is ShapeKind.BoundingBox);
        var part = new PartSettings { Part = ShapePart.Surface, Color = Red };

        // Act
        var count = CountPixels(definition, part, transparencyPercent: 100);

        // Assert
        await Assert.That(count).IsEqualTo(0);
    }

    public static IEnumerable<(ShapeKind Kind, ShapePart Part)> ReadParts()
    {
        return ShapeDefinition.All.SelectMany(static definition => definition.Parts.Where(static part => part.HasColor).Select(part => (definition.Kind, part.Part)));
    }

    private static int CountPixels(ShapeDefinition definition, PartSettings part, int transparencyPercent = 0)
    {
        var size = new PixelSize(300, 208);
        var drawing = new ShapeDrawing
        {
            Picture = ShapePicture.Create(definition.Sample),
            ShapeStyle = definition.CreateStyle(new ShapeSettings { TransparencyPercent = transparencyPercent }.WithPart(part))
        };
        drawing.Measure(size.ToSize(1));
        drawing.Arrange(new Rect(size.ToSize(1)));

        using var bitmap = new RenderTargetBitmap(size);
        bitmap.Render(drawing);

        var pixels = new int[size.Width * size.Height];
        var handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);

        try
        {
            bitmap.CopyPixels(new PixelRect(size), handle.AddrOfPinnedObject(), pixels.Length * sizeof(int), size.Width * sizeof(int));
        }
        finally
        {
            handle.Free();
        }

        var color = Color.Parse(Red);

        return pixels.Count(pixel => (pixel & 0xFFFFFF) == (bitmap.Format == Avalonia.Platform.PixelFormats.Rgba8888 ? color.R : color.R << 16));
    }
}
