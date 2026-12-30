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

using TUnit.Assertions.Enums;

namespace RevitLookup.Descriptors.Tests.Geometry;

internal sealed class BoundingBoxXyzDescriptorTests : DocumentTest
{
    [Test]
    [Arguments("Bounds", new[] { "Min", "Max" })]
    [Arguments("MinEnabled", new[] { "X", "Y", "Z" })]
    [Arguments("MaxEnabled", new[] { "X", "Y", "Z" })]
    [Arguments("BoundEnabled", new[] { "Min, X", "Min, Y", "Min, Z", "Max, X", "Max, Y", "Max, Z" })]
    public async Task Decompose_MemberWithIndex_NamesBoundAndDimension(string member, string[] expectedNames)
    {
        // Arrange
        var box = new BoundingBoxXYZ { Min = XYZ.Zero, Max = new XYZ(1, 2, 3) };

        // Act
        var variants = Decompose(box).GetVariants(member);

        // Assert
        await Assert.That(variants.Select(static variant => variant.Description!)).IsEquivalentTo(expectedNames, CollectionOrdering.Matching);
    }

    [Test]
    public async Task Decompose_Bounds_HasMinAndMaxPoint()
    {
        // Arrange
        var box = new BoundingBoxXYZ { Min = XYZ.Zero, Max = new XYZ(1, 2, 3) };

        // Act
        var variants = Decompose(box).GetVariants("Bounds");

        // Assert
        await Assert.That(variants.Select(static variant => ((XYZ)variant.Value!).Z)).IsEquivalentTo([0d, 3d], CollectionOrdering.Matching);
    }
}
