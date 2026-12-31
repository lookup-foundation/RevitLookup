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

using RevitLookup.Backend.Geometry.Shapes;
using RevitLookup.Contracts.Geometry;

namespace RevitLookup.Backend.Tests.Geometry.Shapes;

internal sealed class ShapeSizesTests
{
    [Test]
    public async Task FromStyle_SizesInMillimeters_ConvertsToFeet()
    {
        // Arrange
        var style = new ShapeStyle { Color = "#000000", TransparencyPercent = 0, ExtrusionMillimeters = 304.8, DiameterMillimeters = 609.6, AxisLengthMillimeters = 152.4, ScalePercent = 150 };

        // Act
        var sizes = ShapeSizes.FromStyle(style);

        // Assert
        await Assert.That(sizes).IsEqualTo(new ShapeSizes(Extrusion: 1, Diameter: 2, AxisLength: 0.5, Scale: 1.5));
    }
}
