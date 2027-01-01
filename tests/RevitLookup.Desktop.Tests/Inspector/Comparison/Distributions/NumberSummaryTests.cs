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

using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison.Distributions;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison.Distributions;

internal sealed class NumberSummaryTests
{
    [Test]
    public async Task Create_EqualNumbers_CountsEachObject()
    {
        // Arrange
        var member = SampleSet.CreateValues(SampleSet.CreateLength(100), SampleSet.CreateLength(400), SampleSet.CreateLength(100), new NullValue { Text = "null", Shape = NullShape.Object });

        // Act
        var summary = NumberSummary.Create(member)!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(summary.NumberCount).IsEqualTo(2);
            await Assert.That(summary.ObjectCount).IsEqualTo(3);
            await Assert.That(summary.Minimum).IsEqualTo(100);
            await Assert.That(summary.Maximum).IsEqualTo(400);
            await Assert.That(summary.Average).IsEqualTo(200);
            await Assert.That(summary.Sum).IsEqualTo(600);
        }
    }

    [Test]
    public async Task Create_DifferentUnits_ReturnsNull()
    {
        // Arrange
        var member = SampleSet.CreateValues(SampleSet.CreateLength(100), new QuantityValue { Text = "1 m", Value = 1, Unit = "m", InternalValue = 3.28 });

        // Act, Assert
        await Assert.That(NumberSummary.Create(member)).IsNull();
    }

    [Test]
    public async Task Create_InfiniteNumber_IgnoresIt()
    {
        // Arrange
        var member = SampleSet.CreateValues(SampleSet.CreateNumber(double.PositiveInfinity), SampleSet.CreateNumber(double.NaN), SampleSet.CreateNumber(5));

        // Act, Assert
        await Assert.That(NumberSummary.Create(member)!.Sum).IsEqualTo(5);
    }

    [Test]
    [Arguments(6.5, 70.4, 24.496805186371, null, "24.5 mm")]
    [Arguments(2400, 17600, 3194923.98883557, null, "3,194,924 mm")]
    [Arguments(0.1, 0.2, 0.123456, null, "0.1 mm")]
    [Arguments(0.1001, 0.1002, 0.123456, null, "0.1235 mm")]
    [Arguments(0.1004321, 0.2, 0.123456, null, "0.1235 mm")]
    [Arguments(6.5, 70.4, 24.496805186371, 3, "24.497 mm")]
    [Arguments(5, 5, 5, null, "5 mm")]
    public async Task FormatResult_CalculatedNumber_HasVisibleDigits(double minimum, double maximum, double number, int? digitCount, string expectedText)
    {
        // Arrange
        var summary = NumberSummary.Create(SampleSet.CreateValues(SampleSet.CreateLength(minimum), SampleSet.CreateLength(maximum)))!;

        // Act
        var text = summary.FormatResult(number, new NumberFormat(digitCount));

        // Assert
        await Assert.That(text).IsEqualTo(expectedText);
    }

    [Test]
    [Arguments("12' - 0\"", 12, "13' - 3 5/32\"", 13.263020833333334, "Feet and fractional inches", "1,012' - 7 19/32\"")]
    [Arguments("30°", 30, "45°", 45, "°", "1,013°")]
    [Arguments("5 SF", 5, "7.5 SF", 7.5, "SF", "1,012.6 SF")]
    [Arguments("1:2", 0.5, "1:4", 0.25, "Rise : run", "1,012.63 Rise : run")]
    public async Task FormatResult_AnyUnit_HasNotationOfValues(string firstText, double firstNumber, string secondText, double secondNumber, string unit, string expectedText)
    {
        // Arrange
        var summary = NumberSummary.Create(SampleSet.CreateValues(
            new QuantityValue { Text = firstText, Value = firstNumber, Unit = unit, InternalValue = firstNumber },
            new QuantityValue { Text = secondText, Value = secondNumber, Unit = unit, InternalValue = secondNumber }))!;

        // Act
        var text = summary.FormatResult(1012.6328125, NumberFormat.AllDigits);

        // Assert
        await Assert.That(text).IsEqualTo(expectedText);
    }
}
