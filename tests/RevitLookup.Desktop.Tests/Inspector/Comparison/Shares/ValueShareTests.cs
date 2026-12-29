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
using RevitLookup.Desktop.Inspector.Details;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison.Shares;

internal sealed class ValueShareTests
{
    private const string LevelText = "Level 1, ID311";

    [Test]
    public async Task IsSame_EqualTextsOfValues_DependsOnContent()
    {
        // Arrange
        var number = SampleSet.CreateNumber(1);
        var element = CreateObject("o:1", "d:1/311");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(HasOneValue(number, number)).IsTrue();
            await Assert.That(HasOneValue(element, CreateObject("o:2", "d:1/311"))).IsTrue().Because("both values are the same element");
            await Assert.That(HasOneValue(element, CreateObject("o:2", "d:2/311"))).IsFalse().Because("the elements have equal names");
            await Assert.That(HasOneValue(CreateObject("o:1", identity: null), CreateObject("o:2", identity: null))).IsFalse().Because("nothing compares the objects");
            await Assert.That(HasOneValue(CreateCollection("o:1", itemCount: 29), CreateCollection("o:2", itemCount: 29))).IsFalse().Because("only the numbers of the items are equal");
            await Assert.That(HasOneValue(CreateCollection("o:1", itemCount: 0), CreateCollection("o:2", itemCount: 0))).IsTrue();
            await Assert.That(HasOneValue(CreateCutText(), CreateCutText())).IsFalse().Because("the ends of the texts can be different");
            await Assert.That(HasOneValue(CreateCollection("o:1", itemCount: 29))).IsTrue().Because("the set has one object");
        }
    }

    [Test]
    public async Task CreateSubset_EqualTextsOfDifferentObjects_HasNoCommonValue()
    {
        // Arrange
        var comparison = SampleSet.Create(CreateObject("o:1", "d:1/311"), CreateObject("o:2", "d:2/311"), CreateObject("o:3", "d:1/311"));

        // Act
        var subset = comparison.CreateSubset([0, 1]);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(subset.Members[0].IsDifferent).IsFalse();
            await Assert.That(subset.Members[0].HasOneValue).IsFalse();
        }
    }

    private static bool HasOneValue(params IReadOnlyList<InspectedValue> values)
    {
        return SampleSet.CreateValues(values).HasOneValue;
    }

    private static ObjectValue CreateObject(string objectId, string? identity)
    {
        return new ObjectValue { ObjectId = objectId, Identity = identity, Text = LevelText };
    }

    private static CollectionValue CreateCollection(string objectId, int itemCount)
    {
        return new CollectionValue { ObjectId = objectId, ItemCount = itemCount, FirstItems = [], Text = $"{itemCount} items" };
    }

    private static TextValue CreateCutText()
    {
        return new TextValue { Text = "Fire resistant", Length = 1200 };
    }
}
