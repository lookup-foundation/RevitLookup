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

namespace RevitLookup.Desktop.Tests.Inspector.Details.Pictures;

internal sealed class SurfaceRasterTests
{
    private const double Tolerance = 0.001;

    [Test]
    [Arguments(2, 7)]
    [Arguments(7, 2)]
    public async Task Add_TwoTriangles_ContainsDepthOfNearerOne(double firstDepth, double secondDepth)
    {
        // Arrange
        using var raster = new SurfaceRaster(new Size(20, 20), renderScaling: 1);

        // Act
        AddTriangle(raster, firstDepth);
        AddTriangle(raster, secondDepth);

        // Assert
        await Assert.That(raster.GetDepth(5, 5)).IsEqualTo(7).Within(Tolerance);
    }

    [Test]
    public async Task Add_InclinedTriangle_InterpolatesDepth()
    {
        // Arrange
        using var raster = new SurfaceRaster(new Size(20, 20), renderScaling: 1);

        // Act
        raster.Add(new Vector3D(0, 0, 0), new Vector3D(20, 0, 20), new Vector3D(0, 20, 0), color: null);

        // Assert
        // The depth is the one at the center of the sample, which has a size of 0.25
        await Assert.That(raster.GetDepth(5, 5)).IsEqualTo(5.125).Within(Tolerance);
    }

    [Test]
    [Arguments(1e-9)]
    [Arguments(1e-12)]
    [Arguments(0)]
    public async Task Add_FlatTriangle_CoversNoSample(double height)
    {
        // Arrange
        using var raster = new SurfaceRaster(new Size(20, 20), renderScaling: 1);

        // Act
        raster.Add(new Vector3D(2, 5.05, 1), new Vector3D(18, 5.05 + height, 1), new Vector3D(10, 5.05 + height / 4, 1), color: null);
        raster.Add(new Vector3D(18, 5.05, 1), new Vector3D(2, 5.05 + height, 1), new Vector3D(10, 5.05 + height / 4, 1), color: null);

        // Assert
        await Assert.That(raster.GetDepth(10, 5.05)).IsEqualTo(double.NegativeInfinity);
    }

    [Test]
    [Arguments(-1, 5)]
    [Arguments(5, -1)]
    [Arguments(20, 5)]
    [Arguments(5, 20)]
    public async Task GetDepth_PlaceOutsideDrawing_ReturnsNegativeInfinity(double x, double y)
    {
        // Arrange
        using var raster = new SurfaceRaster(new Size(20, 20), renderScaling: 1);
        raster.Add(new Vector3D(-50, -50, 1), new Vector3D(100, -50, 1), new Vector3D(-50, 100, 1), color: null);

        // Act
        var depth = raster.GetDepth(x, y);

        // Assert
        await Assert.That(depth).IsEqualTo(double.NegativeInfinity);
    }

    private static void AddTriangle(SurfaceRaster raster, double depth)
    {
        raster.Add(new Vector3D(0, 0, depth), new Vector3D(20, 0, depth), new Vector3D(0, 20, depth), color: null);
    }
}
