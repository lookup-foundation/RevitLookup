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
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison.Table;

internal sealed class RowOrderTests
{
    [Test]
    [Arguments(false, new[] { 0, 2, 1, 3 })]
    [Arguments(true, new[] { 1, 2, 0, 3 })]
    public async Task Sort_NumbersWithUnit_ComparesNumbers(bool isDescending, int[] expectedIndexes)
    {
        // Arrange
        var comparison = SampleSet.Create(SampleSet.CreateLength(900), SampleSet.CreateLength(12000), SampleSet.CreateLength(1000), new NullValue { Text = "null", Shape = NullShape.Object });

        // Act
        var rows = Sort(comparison, isDescending);

        // Assert
        await Assert.That(rows.Select(row => row.Index)).IsEquivalentTo(expectedIndexes, CollectionOrdering.Matching).Because("an object without a value is last in both directions");
    }

    [Test]
    [Arguments(false, new[] { 1, 3, 0, 2 })]
    [Arguments(true, new[] { 0, 2, 1, 3 })]
    public async Task Sort_EqualValues_HaveOrderOfSet(bool isDescending, int[] expectedIndexes)
    {
        // Arrange
        var comparison = SampleSet.Create(new TextValue { Text = "b" }, new TextValue { Text = "a" }, new TextValue { Text = "b" }, new TextValue { Text = "a" });

        // Act
        var rows = Sort(comparison, isDescending);

        // Assert
        await Assert.That(rows.Select(row => row.Index)).IsEquivalentTo(expectedIndexes, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(false, new[] { 2, 1, 0 })]
    [Arguments(true, new[] { 0, 1, 2 })]
    public async Task Sort_ObjectsWithOneName_ComparesQuantities(bool isDescending, int[] expectedIndexes)
    {
        // Arrange
        double[] lengths = [12000, 1000, 900];
        var rows = lengths.Select((length, index) =>
        {
            var row = new ItemRow(index, $"o:{index}", content: null, static (_, _) => { });
            row.Show(SampleSet.CreateObject(index) with { Name = "Line", Value = new ObjectValue { ObjectId = $"o:{index}", Text = "Line", Quantity = SampleSet.CreateLength(length) } }, decimalDigitCount: null);

            return row;
        }).ToArray();

        // Act
        var sortedRows = new RowOrder(Member: null, isDescending).Sort(rows, new ObjectComparison(rows.Length));

        // Assert
        await Assert.That(sortedRows.Select(static row => row.Index)).IsEquivalentTo(expectedIndexes, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(false, new[] { 0, 2, 1 })]
    [Arguments(true, new[] { 1, 2, 0 })]
    public async Task Sort_ObjectsWithQuantity_ComparesNumbers(bool isDescending, int[] expectedIndexes)
    {
        // Arrange
        var comparison = SampleSet.Create(CreateLine(900), CreateLine(12000), CreateLine(1000));

        // Act
        var rows = Sort(comparison, isDescending);

        // Assert
        await Assert.That(rows.Select(static row => row.Index)).IsEquivalentTo(expectedIndexes, CollectionOrdering.Matching);

        static ObjectValue CreateLine(double length)
        {
            var quantity = SampleSet.CreateLength(length);

            return new ObjectValue { ObjectId = $"{length}", Text = $"Line, {quantity.Text}", Quantity = quantity };
        }
    }

    [Test]
    public async Task Sort_Names_IgnoresCase()
    {
        // Arrange
        var comparison = new ObjectComparison(objectCount: 3);
        ItemRow[] rows = [CreateRow(0, "beam"), CreateRow(1, "Column"), CreateRow(2, "Arc")];

        // Act
        var sortedRows = new RowOrder(Member: null, IsDescending: false).Sort(rows, comparison);

        // Assert
        await Assert.That(sortedRows.Select(row => row.Name)).IsEquivalentTo(["Arc", "beam", "Column"], CollectionOrdering.Matching);
    }

    private static ItemRow[] Sort(ObjectComparison comparison, bool isDescending)
    {
        ItemRow[] rows = [.. Enumerable.Range(0, comparison.ObjectCount).Select(index => CreateRow(index, "Wall"))];

        return new RowOrder(comparison.Members[0].Key, isDescending).Sort(rows, comparison);
    }

    private static ItemRow CreateRow(int index, string name)
    {
        var row = new ItemRow(index, $"o:{index}", content: null, (_, _) => { });
        row.Show(SampleSet.CreateObject(index) with { Name = name }, decimalDigitCount: null);

        return row;
    }
}
