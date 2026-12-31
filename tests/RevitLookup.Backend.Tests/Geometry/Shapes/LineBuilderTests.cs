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

namespace RevitLookup.Backend.Tests.Geometry.Shapes;

internal sealed class LineBuilderTests
{
    [Test]
    [Arguments(10, 0.2)]
    [Arguments(0.5, 0.1)]
    public async Task CreateArrows_EachLength_LimitsHead(double length, double headSize)
    {
        // Act
        var lines = LineBuilder.CreateArrows(new Arrow(ModelVector.BasisX, ModelVector.BasisX, length)).GetLines();

        // Assert
        var end = new ModelVector(1 + length, 0, 0);
        await Assert.That(lines).IsEquivalentTo([
            (ModelVector.BasisX, end),
            (end, new ModelVector(end.X - headSize, headSize / 2, 0)),
            (end, new ModelVector(end.X - headSize, -headSize / 2, 0))
        ]);
    }

    [Test]
    public async Task CreateArrows_VerticalArrow_HasHead()
    {
        // Act
        var lines = LineBuilder.CreateArrows(new Arrow(ModelVector.Zero, -ModelVector.BasisZ, Length: 1)).GetLines();

        // Assert
        var end = new ModelVector(0, 0, -1);
        await Assert.That(lines).IsEquivalentTo([
            (ModelVector.Zero, end),
            (end, new ModelVector(0.1, 0, -0.8)),
            (end, new ModelVector(-0.1, 0, -0.8))
        ]);
    }
}
