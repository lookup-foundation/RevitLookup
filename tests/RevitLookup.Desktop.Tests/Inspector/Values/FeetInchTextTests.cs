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

using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Tests.Inspector.Values;

internal sealed class FeetInchTextTests
{
    [Test]
    [Arguments("12' - 3 5/32\"", 32)]
    [Arguments("12' - 3 1/2\"", 2)]
    [Arguments("12'-3 1/256\"", 256)]
    [Arguments("-12' - 3\"", 1)]
    [Arguments("12'", 1)]
    [Arguments("3 5/32\"", null)]
    [Arguments("45° 30' 00\"", null)]
    [Arguments("3745 mm", null)]
    [Arguments("", null)]
    public async Task FindDenominator_TextOfRevit_ReturnsFractionOfFeetAndInches(string text, int? expectedDenominator)
    {
        // Act, Assert
        await Assert.That(FeetInchText.FindDenominator(text)).IsEqualTo(expectedDenominator);
    }

    [Test]
    [Arguments(12.263020833333334, 32, "12' - 3 5/32\"")]
    [Arguments(12.263020833333334, 1, "12' - 3\"")]
    [Arguments(12.5, 32, "12' - 6\"")]
    [Arguments(1234.0208333333333, 32, "1,234' - 0 1/4\"")]
    [Arguments(-0.5, 32, "-0' - 6\"")]
    [Arguments(-0.0001, 32, "0' - 0\"")]
    [Arguments(0.99999, 32, "1' - 0\"")]
    public async Task Format_Length_ReturnsNotationOfRevit(double feet, int denominator, string expectedText)
    {
        // Act, Assert
        await Assert.That(FeetInchText.Format(feet, denominator)).IsEqualTo(expectedText);
    }
}
