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

namespace RevitLookup.Descriptors.Tests.Geometry;

internal sealed class SolidDescriptorTests : DocumentTest
{
    [Test]
    public async Task Decompose_Solid_HasNameOfClassAndVolume()
    {
        // Arrange
        var profile = CurveLoop.Create(
        [
            Line.CreateBound(XYZ.Zero, new XYZ(2, 0, 0)),
            Line.CreateBound(new XYZ(2, 0, 0), new XYZ(2, 2, 0)),
            Line.CreateBound(new XYZ(2, 2, 0), new XYZ(0, 2, 0)),
            Line.CreateBound(new XYZ(0, 2, 0), XYZ.Zero)
        ]);

        var solid = GeometryCreationUtilities.CreateExtrusionGeometry([profile], XYZ.BasisZ, extrusionDist: 2);

        // Act
        var decomposition = Decompose(solid);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(decomposition.Name).IsEqualTo(nameof(Solid));
            await Assert.That((decomposition.Descriptor as IDescriptorMeasurer)?.Quantity).IsEqualTo((solid.Volume, SpecTypeId.Volume));
        }
    }
}
