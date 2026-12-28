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
using Avalonia.Media;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Details.Pictures;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class LayersDrawingTests
{
    private const int MaxLetterSpace = 5;

    [Test]
    [Arguments(124, true)]
    [Arguments(1234.56789012345, false)]
    public async Task Render_NarrowPane_HasSpaceBetweenLabels(double thickness, bool isComplete)
    {
        // Act
        var narrowLabels = FindLabels(CreateDrawing(thickness), width: 180);
        var wideLabels = FindLabels(CreateDrawing(thickness), width: 400);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(narrowLabels).Count().IsEqualTo(3);
            await Assert.That(wideLabels).Count().IsEqualTo(3);
            await Assert.That(Math.Abs(wideLabels[1] - narrowLabels[1]) <= 1).IsEqualTo(isComplete).Because("a short thickness is visible completely");
        }
    }

    // Returns the widths of the labels in pixels
    private static IReadOnlyList<int> FindLabels(LayersDrawing drawing, int width)
    {
        var pixels = drawing.ReadPixels(new PixelSize(width, height: 160));
        var columns = Enumerable.Range(0, pixels.Length).Where(index => pixels[index].A > 0).Select(index => index % width).Distinct().Order().ToArray();
        int[] starts = [columns[0], .. columns.Skip(1).Zip(columns, static (right, left) => (Right: right, Space: right - left)).Where(static column => column.Space > MaxLetterSpace).Select(static column => column.Right)];
        int[] ends = [.. starts.Skip(1).Select(start => columns.Last(column => column < start)), columns[^1]];

        return ends.Zip(starts, static (end, start) => end - start + 1).ToArray();
    }

    // Without a color of the layer and a brush for its frame, only the labels are visible
    private static LayersDrawing CreateDrawing(double thickness)
    {
        return new LayersDrawing
        {
            Picture = LayersPicture.Create([new CompoundStructureLayer { Function = "Structure", WidthMillimeters = thickness }], decimalDigitCount: null),
            LabelBrush = Brushes.Red
        };
    }
}
