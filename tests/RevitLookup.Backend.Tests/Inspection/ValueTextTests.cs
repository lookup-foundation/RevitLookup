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

using RevitLookup.Backend.Inspection.Values;

namespace RevitLookup.Backend.Tests.Inspection;

internal sealed class ValueTextTests
{
    [Test]
    [Arguments(3048.0, "mm", "3048 mm")]
    [Arguments(0.1 * 304.8, "mm", "30.48 mm")]
    [Arguments(-0.0, "SF", "0 SF")]
    [Arguments(45.5, "°", "45.5°")]
    [Arguments(10.25, "'", "10.25'")]
    [Arguments(3.0, "\"", "3\"")]
    public async Task FormatQuantity_Symbol_FollowsTheNumber(double number, string symbol, string expectedText)
    {
        // Act
        var text = ValueText.FormatQuantity(number, symbol);

        // Assert
        await Assert.That(text).IsEqualTo(expectedText);
    }

    [Test]
    [Arguments(100_000.1, 100_900.4, 900.3)]
    [Arguments(-50.0, 2050.0, 2100.0)]
    [Arguments(0.1, 0.3, 0.2)]
    [Arguments(0.0, 200.123456789012, 200.123456789012)]
    public async Task RoundDifference_TwoCoordinates_HasTheirPrecision(double start, double end, double expectedDifference)
    {
        // Act
        var difference = ValueText.RoundDifference(end - start, end);

        // Assert
        await Assert.That(difference).IsEqualTo(expectedDifference);
    }
}
