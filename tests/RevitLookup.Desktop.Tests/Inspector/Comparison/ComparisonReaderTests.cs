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

using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Items;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison;

internal sealed class ComparisonReaderTests
{
    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(2)]
    [Arguments(144)]
    [Arguments(5000)]
    public async Task Spread_AnyCount_ReturnsEachRowOnce(int rowCount)
    {
        // Arrange
        var rows = CreateRows(rowCount);

        // Act
        var spreadRows = ComparisonReader.Spread(rows).ToArray();

        // Assert
        await Assert.That(spreadRows).Count().IsEqualTo(rowCount);
        await Assert.That(spreadRows.Select(row => row.Index).Order().SequenceEqual(rows.Select(row => row.Index))).IsTrue();
    }

    [Test]
    public async Task Spread_FirstRows_DescribeEachPartOfSet()
    {
        // Arrange
        const int partCount = 10;
        var rows = CreateRows(300_000);

        // Act
        var firstRows = ComparisonReader.Spread(rows).Take(100);
        var countsOfParts = firstRows.CountBy(row => row.Index * partCount / rows.Length).Select(part => part.Value).ToArray();

        // Assert
        await Assert.That(countsOfParts).Count().IsEqualTo(partCount);
        await Assert.That(countsOfParts).All(count => count is >= 9 and <= 11);
    }

    private static ItemRow[] CreateRows(int count)
    {
        return [.. Enumerable.Range(0, count).Select(index => new ItemRow(index, $"o:{index}", content: null, (_, _) => { }))];
    }
}
