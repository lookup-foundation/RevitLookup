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

using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Desktop.Geometry;

namespace RevitLookup.Desktop.Tests.Geometry;

internal sealed class ShapePreviewExtensionsTests
{
    [Test]
    [Arguments(ShapeKind.BoundingBox)]
    [Arguments(ShapeKind.Face)]
    [Arguments(ShapeKind.Curve)]
    [Arguments(ShapeKind.Point)]
    [Arguments(ShapeKind.UnknownFutureValue)]
    public async Task CreateGeometry_NoPoints_ReturnsNull(ShapeKind kind)
    {
        // Act
        var geometry = CreatePreview(kind, []).CreateGeometry();

        // Assert
        await Assert.That(geometry).IsNull();
    }

    private static ShapePreview CreatePreview(ShapeKind kind, IReadOnlyList<(double X, double Y, double Z)> points)
    {
        return new ShapePreview
        {
            ShapeKind = kind,
            DocumentId = "d:1",
            Path = "875211",
            Points = points.Select(static point => new ShapePoint { XMillimeters = point.X, YMillimeters = point.Y, ZMillimeters = point.Z }).ToArray(),
            Triangles = [],
            Lines = []
        };
    }
}
