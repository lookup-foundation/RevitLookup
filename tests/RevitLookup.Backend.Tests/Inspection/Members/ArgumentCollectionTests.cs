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

internal sealed class ArgumentCollectionTests
{
    [Test]
    [Arguments("", new string[0])]
    [Arguments("1001, 1002", new[] { "1001", "1002" })]
    [Arguments("(0, 0, 1), (1, 0, 0)", new[] { "(0, 0, 1)", "(1, 0, 0)" })]
    public async Task Split_Text_ReturnsItems(string text, string[] expectedItems)
    {
        await Assert.That(ArgumentCollection.Split(text)).IsEquivalentTo(expectedItems, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(typeof(int[]))]
    [Arguments(typeof(List<int>))]
    [Arguments(typeof(HashSet<int>))]
    [Arguments(typeof(IEnumerable<int>))]
    [Arguments(typeof(ICollection<int>))]
    [Arguments(typeof(IList<int>))]
    [Arguments(typeof(ISet<int>))]
    [Arguments(typeof(IReadOnlyCollection<int>))]
    [Arguments(typeof(IReadOnlyList<int>))]
    public async Task Create_CollectionOfNumbers_ReturnsInstance(Type type)
    {
        // Act
        var itemType = ArgumentCollection.FindItemType(type);
        var collection = ArgumentCollection.Create(type, new[] { 1, 2 });

        // Assert
        await Assert.That(itemType).IsEqualTo(typeof(int));
        await Assert.That(type.IsInstanceOfType(collection)).IsTrue();
        await Assert.That((IEnumerable<int>)collection).IsEquivalentTo([1, 2]);
    }

    [Test]
    [Arguments(typeof(string))]
    [Arguments(typeof(int?))]
    [Arguments(typeof(int[,]))]
    [Arguments(typeof(SortedSet<int>))]
    [Arguments(typeof(IDictionary<int, int>))]
    public async Task FindItemType_OtherType_ReturnsNull(Type type)
    {
        await Assert.That(ArgumentCollection.FindItemType(type)).IsNull();
    }
}
