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

using RevitLookup.Descriptors.Previews;

namespace RevitLookup.Descriptors.Tests.Geometry;

internal sealed class ShapePreviewTests : DocumentTest
{
    [Test]
    public async Task GetPreviewSource_Line_ReturnsBoundLine()
    {
        // Arrange
        var boundLine = Line.CreateBound(XYZ.Zero, new XYZ(10, 0, 0));
        var unboundLine = Line.CreateUnbound(XYZ.Zero, XYZ.BasisX);

        // Act
        var boundSource = GetPreviewSource(boundLine);
        var unboundSource = GetPreviewSource(unboundLine);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(boundSource).IsEqualTo(new ShapeSource(boundLine));
            await Assert.That(unboundSource).IsNull().Because("an infinite line has no end points");
        }
    }

    [Test]
    public async Task GetPreviewSource_Vector_ReturnsVectorWithLength()
    {
        // Arrange
        var position = new XYZ(10, 0, 0);
        var direction = XYZ.BasisZ;

        // Act
        var positionSource = GetPreviewSource(position);
        var directionSource = GetPreviewSource(direction);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(positionSource).IsEqualTo(new ShapeSource(position));
            await Assert.That(directionSource).IsNull().Because("a vector of one unit is a direction");
        }
    }

    private static PreviewSource? GetPreviewSource(object value)
    {
        return ((IDescriptorPreviewer)RevitDescriptors.Default.GetDescriptor(value)!).GetPreviewSource();
    }
}
