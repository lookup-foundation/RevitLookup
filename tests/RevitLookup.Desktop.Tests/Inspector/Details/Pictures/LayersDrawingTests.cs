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
    [Arguments(200)]
    [Arguments(1234.56789012345)]
    public async Task Render_Thickness_HasSpaceBetweenLabels(double thickness)
    {
        // Arrange
        var size = new PixelSize(width: 180, height: 160);

        // Act
        var pixels = CreateDrawing(thickness).ReadPixels(size);

        // Assert
        var columns = Enumerable.Range(0, pixels.Length).Where(index => pixels[index].A > 0).Select(index => index % size.Width).Distinct().Order().ToArray();
        var spaces = columns.Zip(columns.Skip(1), static (left, right) => right - left).Where(static space => space > MaxLetterSpace);

        await Assert.That(spaces).Count().IsEqualTo(2);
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
