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
using Avalonia.Controls.Documents;
using Avalonia.Media;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Details.Pictures;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class LayersDrawingTests
{
    private const string WindowFont = "fonts:Inter#Inter";
    private const double LongThickness = 1234.56789012345;
    private const double LabelSpacing = 8;
    private const double Tolerance = 0.1;

    private static readonly PixelSize NarrowSize = new(width: 180, height: 160);
    private static readonly PixelSize WideSize = new(width: 400, height: 160);

    [Test]
    [Arguments(WindowFont, 124)]
    [Arguments(WindowFont, LongThickness)]
    [Arguments(FontFamily.DefaultFontFamilyName, 124)]
    [Arguments(FontFamily.DefaultFontFamilyName, LongThickness)]
    public async Task CreateLabels_NarrowPane_HasSpaceBetweenLabels(string font, double thickness)
    {
        // Act
        var places = CreateDrawing(thickness, font).CreateLabels(NarrowSize.ToSize(1)).Select(static label => label.Bounds).ToArray();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(places).Count().IsEqualTo(3);
            await Assert.That(places[2].X - places[0].Right).IsGreaterThan(LabelSpacing - Tolerance);
            await Assert.That(places[1].Y > places[0].Y || places[1].X - places[0].Right > LabelSpacing - Tolerance && places[2].X - places[1].Right > LabelSpacing - Tolerance).IsTrue().Because("the thickness has its own line or the space between the other labels");
            await Assert.That(places[0].X).IsGreaterThan(0);
            await Assert.That(places[2].Right).IsLessThan(NarrowSize.Width);
        }
    }

    [Test]
    [Arguments(180, 124)]
    [Arguments(180, LongThickness)]
    [Arguments(136, 124)]
    public async Task CreateLabels_NarrowPane_ShowsCompleteThickness(double width, double thickness)
    {
        // Arrange
        var drawing = CreateDrawing(thickness, WindowFont);

        // Act
        var narrowWidth = drawing.CreateLabels(new Size(width, NarrowSize.Height))[1].Text.Width;
        var completeWidth = drawing.CreateLabels(WideSize.ToSize(1))[1].Text.Width;

        // Assert
        await Assert.That(narrowWidth).IsEqualTo(completeWidth).Within(Tolerance);
    }

    [Test]
    public async Task Render_Labels_DrawsThemAtTheirPlaces()
    {
        // Arrange
        var drawing = CreateDrawing(thickness: 124, WindowFont);

        // Act
        var pixels = drawing.ReadPixels(NarrowSize);
        var labels = drawing.CreateLabels(NarrowSize.ToSize(1));

        // Assert
        var points = Enumerable.Range(0, pixels.Length).Where(index => pixels[index].A > 0).Select(static index => new Point(index % NarrowSize.Width + 0.5, index / NarrowSize.Width + 0.5)).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(labels).All(label => points.Any(label.Bounds.Contains));
            await Assert.That(points).All(point => labels.Any(label => label.Bounds.Inflate(LabelSpacing / 2).Contains(point)));
        }
    }

    // Without a color of the layer and a brush for its frame, only the labels are visible
    private static LayersDrawing CreateDrawing(double thickness, string font)
    {
        var width = ProjectUnits.Metric.Convert(SampleQuantity.FromMillimeters(thickness));

        return new LayersDrawing
        {
            Picture = LayersPicture.Create(new CompoundStructurePreview { Layers = [new CompoundStructureLayer { Function = "Structure", WidthMillimeters = thickness, Width = width }], Width = width }, decimalDigitCount: null),
            LabelBrush = Brushes.Red,
            [TextElement.FontFamilyProperty] = new FontFamily(font)
        };
    }
}
