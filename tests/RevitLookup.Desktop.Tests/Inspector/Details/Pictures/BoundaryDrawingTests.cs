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
using RevitLookup.Desktop.Geometry.Options;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Playground.Revit.Model.Units;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Details.Pictures;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class BoundaryDrawingTests
{
    private static readonly PixelSize Size = new(276, 208);

    [Test]
    public async Task Render_LongSegments_HasArrowOnEachOfThem()
    {
        // Act
        var count = CreateArrows([(0, 0), (8, 0), (8, 4), (4, 4), (4, 8), (0, 8)]).CountRegions(Size);

        // Assert
        await Assert.That(count).IsEqualTo(6);
    }

    [Test]
    public async Task Render_ShortSegments_HasArrowsOnlyOnLongSegments()
    {
        // Act
        var count = CreateArrows([(0.6, 0), (8, 0), (8, 6), (0, 6), (0, 0.6), (0.6, 0.6)]).CountRegions(Size);

        // Assert
        await Assert.That(count).IsEqualTo(4);
    }

    [Test]
    public async Task Render_Boundary_HasColorOfArrowsInSettings()
    {
        // Act
        var pixels = CreateArrows([(0, 0), (8, 0), (8, 6), (0, 6)]).ReadPixels(Size);

        // Assert
        await Assert.That(pixels).Contains(ShapeDefinition.ArrowColor);
    }

    // Without a brush for the boundary, only the arrows are visible
    private static BoundaryDrawing CreateArrows(IReadOnlyList<(double X, double Y)> corners)
    {
        var points = corners.Select(static corner => new BoundaryPoint { XMillimeters = corner.X * 1000, YMillimeters = corner.Y * 1000 }).ToArray();
        var segments = points.Select((point, index) => new BoundarySegment { Points = [point, points[(index + 1) % points.Length]] }).ToArray();

        return new BoundaryDrawing
        {
            Picture = BoundaryPicture.Create(new RoomBoundaryPreview { Loops = [new BoundaryLoop { Segments = segments }], Area = ProjectUnits.Metric.Convert(SampleQuantity.FromSquareMeters(1)) })
        };
    }
}
