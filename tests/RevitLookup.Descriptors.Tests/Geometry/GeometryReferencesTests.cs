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

#if REVIT2023_OR_GREATER
using RevitLookup.Descriptors.Geometry;

namespace RevitLookup.Descriptors.Tests.Geometry;

internal sealed class GeometryReferencesTests : DocumentTest
{
    [Test]
    public async Task Find_GeometryOfWall_ReturnsReferences()
    {
        // Arrange
        var wall = CreateWall();
        var solid = wall.get_Geometry(new Options { ComputeReferences = true }).OfType<Solid>().Single();
        var face = solid.Faces.get_Item(0);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GeometryReferences.Find(face).Single().ElementId).IsEqualTo(wall.Id);
            await Assert.That(GeometryReferences.Find(solid).Count).IsGreaterThanOrEqualTo(solid.Faces.Size);
            await Assert.That(GeometryReferences.Find(XYZ.Zero)).IsEmpty();
        }
    }
}
#endif
