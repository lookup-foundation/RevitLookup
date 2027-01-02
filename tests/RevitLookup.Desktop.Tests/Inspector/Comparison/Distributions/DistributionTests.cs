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
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison.Distributions;

internal sealed class DistributionTests
{
    [Test]
    public async Task GetFrequentValues_MoreValuesThanMaximum_ReturnsMostFrequentOnes()
    {
        // Arrange
        var member = SampleSet.CreateValues([.. new[] { 1, 2, 2, 3, 3, 3, 4, 4, 4, 4 }.Select(number => SampleSet.CreateNumber(number))]);

        // Act
        var values = new Distribution(member, NumberFormat.AllDigits).GetFrequentValues(maxCount: 2);

        // Assert
        await Assert.That(values.All.Select(value => (value.Text, value.ObjectCount))).IsEquivalentTo([("4", 4), ("3", 3), ("2 other values", 3)], CollectionOrdering.Matching);
        await Assert.That(values.Rest!.ValueIndexes).IsEquivalentTo([0, 1]);
    }

    [Test]
    public async Task GetFrequentValues_OneValueMoreThanMaximum_ReturnsAllValues()
    {
        // Arrange
        var member = SampleSet.CreateValues([.. new[] { 1, 2, 2, 3, 3, 3 }.Select(number => SampleSet.CreateNumber(number))]);

        // Act
        var values = new Distribution(member, NumberFormat.AllDigits).GetFrequentValues(maxCount: 2);

        // Assert
        await Assert.That(values.Values.Select(value => value.Text)).IsEquivalentTo(["3", "2", "1"], CollectionOrdering.Matching);
        await Assert.That(values.Rest).IsNull();
    }

    [Test]
    [Arguments(new double[] { 7, 7 }, "1 value")]
    [Arguments(new double[] { 7, 7, 8 }, "2 values")]
    [Arguments(new double[] { 7, 8 }, "2 unique values")]
    public async Task CountText_ValuesOfObjects_ReturnsNumberOfDifferentValues(double[] numbers, string expectedText)
    {
        // Arrange
        var member = SampleSet.CreateValues([.. numbers.Select(SampleSet.CreateNumber)]);

        // Act
        var distribution = new Distribution(member, NumberFormat.AllDigits);

        // Assert
        await Assert.That(distribution.CountText).IsEqualTo(expectedText);
    }

    [Test]
    public async Task GetFrequentValues_ValuesOfSingleObjects_JoinsThem()
    {
        // Arrange
        var member = SampleSet.CreateValues([.. new[] { 7, 7, 7, 7, 7, 7, 1, 2, 3, 4, 5 }.Select(number => SampleSet.CreateNumber(number))]);

        // Act
        var values = new Distribution(member, NumberFormat.AllDigits).GetFrequentValues(maxCount: 4);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(values.All.Select(value => (value.Text, value.ObjectCount))).IsEquivalentTo([("7", 6), ("5 unique values", 5)], CollectionOrdering.Matching);
            await Assert.That(values.HasMostObjects).IsTrue();
        }
    }

    [Test]
    public async Task GetFrequentValues_ManySmallGroups_DescribeFewObjects()
    {
        // Arrange
        var member = SampleSet.CreateValues([.. Enumerable.Range(0, 200).Select(index => SampleSet.CreateNumber(index % 100))]);

        // Act
        var values = new Distribution(member, NumberFormat.AllDigits).GetFrequentValues(maxCount: 4);

        // Assert
        await Assert.That(values.HasMostObjects).IsFalse();
        await Assert.That(values.Rest!.ObjectCount).IsEqualTo(192);
    }

    [Test]
    public async Task GetFrequentValues_Weights_ReturnsSingleObjectWithLargestWeight()
    {
        // Arrange
        double[] weights = [1, 50, 2, 3];
        var member = SampleSet.CreateValues([.. Enumerable.Range(0, weights.Length).Select(index => SampleSet.CreateNumber(index))]);

        // Act
        var values = new Distribution(member, NumberFormat.AllDigits).GetFrequentValues(maxCount: 1, index => weights[index]);

        // Assert
        await Assert.That(values.All.Select(value => value.Text)).IsEquivalentTo(["1", "3 unique values"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetFrequentValues_NumbersEqualAfterRounding_ReturnsOneValue()
    {
        // Arrange
        var member = SampleSet.CreateValues(SampleSet.CreateLength(200.01), SampleSet.CreateLength(300), SampleSet.CreateLength(199.99));

        // Act
        var values = new Distribution(member, new NumberFormat(1)).GetFrequentValues(maxCount: 4).Values;

        // Assert
        await Assert.That(values.Select(value => (value.Text, value.ObjectCount))).IsEquivalentTo([("200 mm", 2), ("300 mm", 1)], CollectionOrdering.Matching);
        await Assert.That(values[0].ValueIndexes).IsEquivalentTo([0, 2]);
    }

    [Test]
    public async Task GetFrequentValues_EmptyText_ReturnsQuotes()
    {
        // Arrange
        var member = SampleSet.CreateValues(new TextValue { Text = string.Empty });

        // Act
        var values = new Distribution(member, NumberFormat.AllDigits).GetFrequentValues(maxCount: 1).Values;

        // Assert
        await Assert.That(values[0].Text).IsEqualTo("\"\"");
    }

    [Test]
    [Arguments(11, false)]
    [Arguments(12, true)]
    public async Task HasRanges_CountOfNumbers_IsTrueFromCountOfRanges(int numberCount, bool hasRanges)
    {
        // Arrange
        var member = SampleSet.CreateValues([.. Enumerable.Range(1, numberCount).Select(number => SampleSet.CreateLength(number))]);

        // Act
        var distribution = new Distribution(member, NumberFormat.AllDigits);

        // Assert
        await Assert.That(distribution.HasRanges).IsEqualTo(hasRanges);
    }

    [Test]
    public async Task GetRanges_NumbersWithStep_ReturnsRangesWithSameCountOfNumbers()
    {
        // Arrange
        var member = SampleSet.CreateValues([.. Enumerable.Range(0, 17).Select(index => SampleSet.CreateLength(2400 + 100 * index))]);

        // Act
        var ranges = new Distribution(member, NumberFormat.AllDigits).GetRanges();

        // Assert
        await Assert.That(ranges.Select(range => range.ObjectCount)).IsEquivalentTo([2, 2, 2, 2, 2, 2, 2, 2, 1], CollectionOrdering.Matching);
        await Assert.That(ranges[0].Text).IsEqualTo("2,400 mm – 2,600 mm");
    }

    [Test]
    [Arguments(0.1, 24)]
    [Arguments(0.7, 100)]
    [Arguments(1e-7, 60)]
    [Arguments(1e9, 12)]
    public async Task GetRanges_StepWithErrorOfDivision_DividesNumbersEqually(double step, int numberCount)
    {
        // Arrange
        var member = SampleSet.CreateValues([.. Enumerable.Range(0, numberCount).Select(index => SampleSet.CreateNumber(3 + index * step))]);

        // Act
        var ranges = new Distribution(member, NumberFormat.AllDigits).GetRanges();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(ranges.Count).IsLessThanOrEqualTo(Distribution.RangeCount);
            await Assert.That(ranges.Sum(range => range.ObjectCount)).IsEqualTo(numberCount);
            await Assert.That(ranges.SkipLast(1).Select(range => range.ObjectCount).Distinct()).HasSingleItem();
        }
    }

    [Test]
    public async Task GetRanges_AnyNumbers_ContainEachObjectOnce()
    {
        // Arrange
        var random = new Random(512);
        var member = SampleSet.CreateValues([.. Enumerable.Range(0, 1000).Select(_ => SampleSet.CreateNumber(random.NextDouble() * 1e6 - 5e5))]);

        // Act
        var ranges = new Distribution(member, NumberFormat.AllDigits).GetRanges();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(ranges).Count().IsEqualTo(Distribution.RangeCount);
            await Assert.That(ranges.SelectMany(range => range.ValueIndexes).Distinct()).Count().IsEqualTo(member.Frequencies.Count);
            await Assert.That(ranges.Sum(range => range.ObjectCount)).IsEqualTo(1000);
        }
    }
}
