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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Tests.Revit.Inspection;

internal sealed class EmulatedUnitsTests
{
    [Test]
    [Arguments(QuantityUnitSystem.Project, new[] { "304.8 mm", "0.09290304 m²", "0.028316846592 m³", "57.2957795130823°" })]
    [Arguments(QuantityUnitSystem.Imperial, new[] { "1' - 0\"", "1 SF", "1 CF", "57.2957795130823°" })]
    public async Task Convert_Number_HasTextInUnitsOfRequest(QuantityUnitSystem units, string[] expectedTexts, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var document = await connection.OpenAsync("Document", cancellationToken);

        // Act
        var result = await connection.Client.Inspection.ConvertAsync(new ConvertNumberRequest { ObjectId = document.ObjectId, Value = 1, Units = units }, cancellationToken);

        // Assert
        await Assert.That([result.Length.Text, result.Area.Text, result.Volume.Text, result.Angle.Text]).IsEquivalentTo(expectedTexts, CollectionOrdering.Matching);
    }
}
