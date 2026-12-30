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

internal sealed class CurveDescriptorTests : DocumentTest
{
    [Test]
    [Arguments(nameof(Curve.GetEndPoint))]
    [Arguments(nameof(Curve.GetEndParameter))]
    [Arguments(nameof(Curve.GetEndPointReference))]
    public async Task Decompose_MemberWithIndexOfEnd_HasStartAndEnd(string member)
    {
        // Arrange
        var line = Line.CreateBound(XYZ.Zero, new XYZ(10, 0, 0));

        // Act
        var variants = Decompose(line).GetVariants(member);

        // Assert
        await Assert.That(variants.Select(static variant => variant.Description!)).IsEquivalentTo(["Start", "End"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Decompose_LocationCurve_HasStartAndEnd()
    {
        // Arrange
        var wall = CreateWall();

        // Act
        var variants = Decompose(wall.Location).GetVariants("JoinType");

        // Assert
        await Assert.That(variants.Select(static variant => variant.Description!)).IsEquivalentTo(["Start", "End"], CollectionOrdering.Matching);
    }
}
