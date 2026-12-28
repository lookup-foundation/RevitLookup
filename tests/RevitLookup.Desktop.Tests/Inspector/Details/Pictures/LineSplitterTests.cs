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
using RevitLookup.Desktop.Inspector.Details.Pictures;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.Inspector.Details.Pictures;

internal sealed class LineSplitterTests
{
    private const double SurfaceDepth = 10;

    [Test]
    public async Task Split_LineBehindSurface_HasHiddenPartAtSurface()
    {
        // Arrange
        using var raster = CreateSquare();

        // Act
        var parts = new LineSplitter(raster).Split([new Vector3D(0, 20, 0), new Vector3D(40, 20, 0)]);

        // Assert
        await Assert.That(parts.Select(static part => part.Visibility)).IsEquivalentTo([LineVisibility.Outer, LineVisibility.Hidden, LineVisibility.Outer], CollectionOrdering.Matching);
        await Assert.That(parts[1].Points[0].X).IsEqualTo(10).Within(1);
        await Assert.That(parts[1].Points[^1].X).IsEqualTo(30).Within(1);
    }

    [Test]
    [Arguments(20, LineVisibility.Inner)]
    [Arguments(10, LineVisibility.Outer)]
    [Arguments(30, LineVisibility.Outer)]
    public async Task Split_LineOnSurface_IsOuterOnlyAtBorder(double y, LineVisibility visibility)
    {
        // Arrange
        using var raster = CreateSquare();

        // Act
        var parts = new LineSplitter(raster).Split([new Vector3D(12, y, SurfaceDepth), new Vector3D(28, y, SurfaceDepth)]);

        // Assert
        var part = await Assert.That(parts).HasSingleItem();
        await Assert.That(part!.Visibility).IsEqualTo(visibility);
        await Assert.That(part.Points).IsEquivalentTo([new Point(12, y), new Point(28, y)], CollectionOrdering.Matching);
    }

    private static SurfaceRaster CreateSquare()
    {
        var raster = new SurfaceRaster(new Size(40, 40), renderScaling: 1);
        raster.Add(new Vector3D(10, 10, SurfaceDepth), new Vector3D(30, 10, SurfaceDepth), new Vector3D(30, 30, SurfaceDepth), color: null);
        raster.Add(new Vector3D(10, 10, SurfaceDepth), new Vector3D(30, 30, SurfaceDepth), new Vector3D(10, 30, SurfaceDepth), color: null);

        return raster;
    }
}
