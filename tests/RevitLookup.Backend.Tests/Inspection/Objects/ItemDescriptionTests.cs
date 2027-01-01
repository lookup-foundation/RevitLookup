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

using System.Collections;
using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection.Objects;

internal sealed class ItemDescriptionTests
{
    private const string CollectionName = "Collection";

    public static IEnumerable<Func<(object?, InspectedValue)>> GetPlainItems()
    {
        yield return () => (null, new NullValue { Shape = NullShape.Object, Text = "null" });
        yield return () => (true, new BooleanValue { Value = true, Text = "true" });
        yield return () => (0.1, new NumberValue { Value = 0.1, Text = "0.1" });
        yield return () => (string.Empty, new TextValue { Text = string.Empty });
        yield return () => (new string('a', 2000), new TextValue { Text = new string('a', 2000) });
        yield return () => (new SampleColor(), new ColorValue { Hex = "#336699", Text = "#336699" });
    }

    [Test]
    [MethodDataSource(nameof(GetPlainItems))]
    public async Task Describe_ItemOfList_HasValueWithoutKey(object? item, InspectedValue expectedValue, CancellationToken cancellationToken)
    {
        // Act
        var result = await DescribeItemsAsync(new List<object?> { item }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.AreVariants).IsFalse();
            await Assert.That(result.Items[0].Value).IsEqualTo(expectedValue);
            await Assert.That(result.Items[0].Key).IsNull();
        }
    }

    [Test]
    public async Task Describe_ItemsWithObjects_HaveValuesThatOpenThem(CancellationToken cancellationToken)
    {
        // Arrange
        using var client = CreateClient(new List<object> { new SampleEdge(1), new List<int> { 1, 2, 3, 4 }, new SampleImage(40, 30) });

        // Act
        var result = await DescribeItemsAsync(client, cancellationToken);

        // Assert
        var collection = (CollectionValue)result.Items[1].Value!;

        using (Assert.Multiple())
        {
            await Assert.That(result.Items.Select(static item => GetObjectId(item.Value!)!)).IsEquivalentTo(result.Items.Select(static item => item.ObjectId), CollectionOrdering.Matching);
            await Assert.That(result.Items.Select(static item => item.Value!.Text)).IsEquivalentTo(["SampleEdge, 304.8 mm", "4 items", "40 × 30 pixels"], CollectionOrdering.Matching);
            await Assert.That(collection.FirstItems).IsEquivalentTo(["1", "2", "3"], CollectionOrdering.Matching);
            await Assert.That(result.Items[1].ItemCount).IsEqualTo(4);
        }
    }

    public static IEnumerable<Func<(object, string, string)>> GetDictionaries()
    {
        yield return static () => (new Dictionary<string, double> { ["Room 001"] = 12.5 }, "\"Room 001\"", "12.5");
        yield return static () => (new Dictionary<string, string?> { ["a \"b\" \\c"] = null }, "\"a \\\"b\\\" \\\\c\"", "null");
        yield return static () => (new Dictionary<int, SampleEdge> { [512] = new(1) }, "512", "SampleEdge, 304.8 mm");
        yield return static () => (new Dictionary<DayOfWeek, int[]> { [DayOfWeek.Friday] = [1, 2] }, "Friday", "2 items");
        yield return static () => (new Dictionary<SampleLayer, bool> { [new SampleLayer("Brick", 0.4)] = true }, "SampleLayer", "true");
        yield return static () => (new Hashtable { [512] = 12.5 }, "512", "12.5");
        yield return static () => (new List<KeyValuePair<string?, int>> { new(null, 1) }, "null", "1");
    }

    [Test]
    [MethodDataSource(nameof(GetDictionaries))]
    public async Task Describe_ItemOfDictionary_HasKeyAndValueForIt(object dictionary, string expectedKey, string expectedText, CancellationToken cancellationToken)
    {
        // Act
        var result = await DescribeItemsAsync(dictionary, cancellationToken);

        // Assert
        var item = result.Items[0];

        using (Assert.Multiple())
        {
            await Assert.That(result.AreVariants).IsFalse();
            await Assert.That(item.Key).IsEqualTo(expectedKey);
            await Assert.That(item.Value!.Text).IsEqualTo(expectedText);
            await Assert.That(GetObjectId(item.Value) ?? item.ObjectId).IsEqualTo(item.ObjectId);
            await Assert.That(item.ItemCount).IsNull();
        }
    }

    [Test]
    public async Task Open_ItemOfDictionary_HasKeyAndValueForIt(CancellationToken cancellationToken)
    {
        // Arrange
        using var client = CreateClient(new Dictionary<string, double> { ["Brick"] = 12.5 });

        // Act
        var item = await client.OpenAsync($"{CollectionName}[\"Brick\"]", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(item.Key).IsEqualTo("\"Brick\"");
            await Assert.That(item.Value!.Text).IsEqualTo("12.5");
        }
    }

    [Test]
    public async Task Describe_Variants_HaveNamesAsKeys(CancellationToken cancellationToken)
    {
        // Arrange
        var variants = Variants.Values<SampleEdge>(3).Add(new SampleEdge(1), "Model").Add(new SampleEdge(2), "Floor \"1\"").Add(new SampleEdge(10));

        // Act
        var result = await DescribeItemsAsync(variants, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.AreVariants).IsTrue();
            await Assert.That(result.Items.Select(static item => item.Key!)).IsEquivalentTo(["\"Model\"", "\"Floor \\\"1\\\"\"", null!], CollectionOrdering.Matching);
            await Assert.That(result.Items.Select(static item => item.Value!.Text)).IsEquivalentTo(["SampleEdge, 304.8 mm", "SampleEdge, 609.6 mm", "SampleEdge, 3048 mm"], CollectionOrdering.Matching);
            await Assert.That(result.Items[0].Description).IsEqualTo("Model, 304.8 mm");
        }
    }

    [Test]
    [Arguments("Sunday", "Monday")]
    [Arguments("Monday", "Tuesday")]
    [Arguments("Tuesday", "Wednesday")]
    public async Task Open_NameOfVariantWithTextOfOtherValue_ReturnsNamedVariant(string name, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        using var client = CreateClient(Variants.Values<string>(3).Add("Monday", "Sunday").Add("Tuesday", "Monday").Add("Wednesday", "Tuesday"));

        // Act
        var variant = await client.OpenAsync($"{CollectionName}[\"{name}\"]", cancellationToken);

        // Assert
        await Assert.That(variant.Name).IsEqualTo(expectedText);
    }

    [Test]
    public async Task Describe_VariantsWithElements_HaveNamesAsKeysAndIdsInDescriptions(CancellationToken cancellationToken)
    {
        // Arrange
        using var client = CreateClient(new object());
        client.Identifiers.Objects[CollectionName] = Variants.Values<SampleElement>(2)
            .Add(client.Document.Add(new SampleWallType { Id = 8, Name = "Wide Lines" }), "Cut")
            .Add(client.Document.Add(new SampleWallType { Id = 9, Name = "Thin Lines" }), "Projection");

        // Act
        var result = await DescribeItemsAsync(client, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Items.Select(static item => item.Key!)).IsEquivalentTo(["\"Cut\"", "\"Projection\""], CollectionOrdering.Matching);
            await Assert.That(result.Items.Select(static item => item.Description!)).IsEquivalentTo(["8", "9"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Describe_ItemWithElementId_ReturnsItsElement(CancellationToken cancellationToken)
    {
        // Arrange
        var wallType = new SampleWallType { Id = 8, Name = "Brick 300" };
        using var client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleElementId>(_ => new RedirectedDescriptor(wallType))
            .Build());

        client.Document.Add(wallType);
        client.Identifiers.Objects[CollectionName] = new List<SampleElementId> { new(wallType.Id) };

        // Act
        var result = await DescribeItemsAsync(client, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Items[0].Name).IsEqualTo("Brick 300");
            await Assert.That(result.Items[0].Element).IsEqualTo(new ElementReference { DocumentId = "d:1", ElementId = 8 });
        }
    }

    [Test]
    public async Task Describe_ItemWithFailedEnumeration_OpensAsObject(CancellationToken cancellationToken)
    {
        // Act
        var result = await DescribeItemsAsync(new List<object> { new FailedCollection() }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Items[0].Value).IsTypeOf<ObjectValue>();
            await Assert.That(result.Items[0].ItemCount).IsNull();
        }
    }

    [Test]
    [Arguments(QuantityUnitSystem.Metric, "SampleEdge, 3048 mm")]
    [Arguments(QuantityUnitSystem.Imperial, "SampleEdge, 10 ft")]
    public async Task Describe_ItemWithQuantity_HasUnitsOfRequest(QuantityUnitSystem units, string expectedText, CancellationToken cancellationToken)
    {
        // Arrange
        using var client = CreateClient(new List<SampleEdge> { new(10) });

        // Act
        var result = await DescribeItemsAsync(client, cancellationToken, units);

        // Assert
        await Assert.That(result.Items[0].Value!.Text).IsEqualTo(expectedText);
    }

    private static async Task<(bool AreVariants, IReadOnlyList<InspectedObject> Items)> DescribeItemsAsync(object collection, CancellationToken cancellationToken)
    {
        using var client = CreateClient(collection);

        return await DescribeItemsAsync(client, cancellationToken);
    }

    private static async Task<(bool AreVariants, IReadOnlyList<InspectedObject> Items)> DescribeItemsAsync(InspectionClient client, CancellationToken cancellationToken, QuantityUnitSystem units = QuantityUnitSystem.Project)
    {
        var collection = await client.OpenAsync(CollectionName, cancellationToken);
        var items = await client.SendAsync(inspection => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = collection.ObjectId }, cancellationToken));
        var result = await client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = items.ObjectIds, Units = units }, cancellationToken));

        return (items.AreVariants, result.Objects);
    }

    private static string? GetObjectId(InspectedValue value)
    {
        return value switch
        {
            ObjectValue item => item.ObjectId,
            CollectionValue collection => collection.ObjectId,
            ImageValue image => image.ObjectId,
            _ => null
        };
    }

    private static InspectionClient CreateClient(object collection)
    {
        var client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleEdge>(static edge => new SampleEdgeDescriptor(edge))
            .Build());

        client.Identifiers.Objects[CollectionName] = collection;

        return client;
    }

    private sealed class RedirectedDescriptor(object substitute) : Descriptor, IDescriptorRedirector
    {
        public bool TryRedirect(string target, out object result)
        {
            result = substitute;

            return true;
        }
    }

    private sealed class FailedCollection : IEnumerable<int>
    {
        public IEnumerator<int> GetEnumerator()
        {
            throw new InvalidOperationException("The iterator is invalid.");
        }

        IEnumerator IEnumerable.GetEnumerator()
        {
            return GetEnumerator();
        }
    }
}
