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

using RevitLookup.Backend.Inspection.Members;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection.Members;

internal sealed class ArgumentTextTests
{
    [Test]
    [Arguments("0, 0.5, 1", new[] { 0, 0.5, 1 })]
    [Arguments("(0,-1)", new[] { 0d, -1d })]
    [Arguments("0, x", new double[0])]
    [Arguments("", new double[0])]
    [Arguments("(0, 1", new double[0])]
    public async Task ParseCoordinates_Text_ReturnsItsNumbers(string text, double[] expectedCoordinates)
    {
        // Act
        var coordinates = ArgumentText.ParseCoordinates(text);

        // Assert
        await Assert.That(coordinates).IsEquivalentTo(expectedCoordinates, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("-2000011", -2000011L)]
    [Arguments("Level 1", null)]
    [Arguments("1.5", null)]
    public async Task ParseId_Text_ReturnsWholeNumber(string text, long? expectedId)
    {
        // Act
        var id = ArgumentText.ParseId(text);

        // Assert
        await Assert.That(id).IsEqualTo(expectedId);
    }
}
