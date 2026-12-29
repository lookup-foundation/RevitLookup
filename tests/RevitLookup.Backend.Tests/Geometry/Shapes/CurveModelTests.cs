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
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Geometry.Shapes;

internal sealed class CurveModelTests
{
    private static readonly ModelVector Start = ModelVector.Zero;
    private static readonly ModelVector Middle = new(4, 0, 0);
    private static readonly ModelVector End = new(4, 3, 0);

    [Test]
    public async Task CreateLoop_ClosedChain_RepeatsOnlyFirstPoint()
    {
        // Act
        var loop = CurveModel.CreateLoop([[Start, Middle], [Middle, End], [End, Start]], isOpen: false);

        // Assert
        await Assert.That(loop.Points).IsEquivalentTo([Start, Middle, End, Start], CollectionOrdering.Matching);
    }

    [Test]
    public async Task CreateLoop_OpenChain_EndsAtLastPoint()
    {
        // Act
        var loop = CurveModel.CreateLoop([[Start, Middle], [Middle, End]], isOpen: true);

        // Assert
        await Assert.That(loop.Points).IsEquivalentTo([Start, Middle, End], CollectionOrdering.Matching);
    }

    [Test]
    public async Task CreateLoop_ChainThroughSamePoint_ContainsEveryCurve()
    {
        // Arrange
        ModelVector[] points = [Start, Middle, End, Middle, new(8, 0, 0)];

        // Act
        var loop = CurveModel.CreateLoop([points], isOpen: true);

        // Assert
        await Assert.That(loop.Points).IsEquivalentTo(points, CollectionOrdering.Matching);
    }

    [Test]
    public async Task CreateLoop_NoCurves_HasNoPoints()
    {
        // Act
        var loop = CurveModel.CreateLoop([], isOpen: false);

        // Assert
        await Assert.That(loop.Points).IsEmpty();
    }
}
