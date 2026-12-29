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
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Details.Pictures;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SheetDrawingTests
{
    private static readonly PixelSize Size = new(276, 208);

    [Test]
    public async Task Render_SeveralViews_HasPlaceOfEachView()
    {
        // Act
        var count = CreateViews(CreateViewport(40, 40), CreateViewport(440, 40), CreateViewport(40, 340)).CountRegions(Size);

        // Assert
        await Assert.That(count).IsEqualTo(3);
    }

    [Test]
    public async Task Render_ViewAtOrigin_IsAtBottomLeft()
    {
        // Act
        var pixels = CreateViews(CreateViewport(0, 0)).ReadPixels(Size);

        // Assert
        var places = Enumerable.Range(0, pixels.Length).Where(index => pixels[index].A > 0).Select(static index => (X: index % Size.Width, Y: index / Size.Width)).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(places.Max(static place => place.X)).IsLessThan(Size.Width / 2);
            await Assert.That(places.Min(static place => place.Y)).IsGreaterThan(Size.Height / 2);
        }
    }

    private static SheetViewport CreateViewport(double x, double y)
    {
        return new SheetViewport { Name = "Level 1", XMillimeters = x, YMillimeters = y, WidthMillimeters = 300, HeightMillimeters = 200 };
    }

    // Without a brush for the frame of the sheet, only the views are visible
    private static SheetDrawing CreateViews(params SheetViewport[] viewports)
    {
        return new SheetDrawing
        {
            Picture = new SheetPicture(new SheetPreview { WidthMillimeters = 841, HeightMillimeters = 594, Width = ProjectUnits.Metric.Convert(SampleQuantity.FromMillimeters(841)), Height = ProjectUnits.Metric.Convert(SampleQuantity.FromMillimeters(594)), Viewports = viewports }),
            AccentBrush = Brushes.Red
        };
    }
}
