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

using LookupEngine.Abstractions.Configuration;
using LookupEngine.Abstractions.Decomposition;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Values;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Inspection;

internal sealed class VariantPathTests : IDisposable
{
    private readonly InspectionClient _client;

    public VariantPathTests()
    {
        _client = new InspectionClient(new DescriptorMapBuilder()
            .Add<SampleWall>(static wall => new ConfiguredDescriptor(configuration =>
            {
                configuration.Extension("Materials").Register(() => Variants.Values<string>(6).Add("Steel", "Studs at 16\"").Add("Air", @"A\B").Add("Brick", "Comments").Add("Paint", "Comments (2)").Add("Glass", "[0]").Add(() => wall.Material, "Finish"));
                configuration.Extension("Walls").Register(() => Variants.Values<List<string>>(2).Add(["Left", "Right"], "Existing.Phase[1]").Add(["Top"], "New"));
                configuration.Extension("Repeated").Register(() => Variants.Values<string>(5).Add("Brick", "Layer").Add("Air", "Cavity").Add(() => wall.Material, "Layer").Add("Paint").Add("Glass", "Line 1\nLine 2"));
            }))
            .Build());

        _client.Document.Add(new SampleWall { Id = 42 });
    }

    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task Describe_VariantsWithDifferentNames_HavePathsWithNames(CancellationToken cancellationToken)
    {
        // Act
        var variants = await GetItemsAsync("42.Materials", cancellationToken);

        // Assert
        await Assert.That(variants.Select(static variant => variant.Path)).IsEquivalentTo(
        [
            """42.Materials["Studs at 16\""]""",
            """42.Materials["A\\B"]""",
            """42.Materials["Comments"]""",
            """42.Materials["Comments (2)"]""",
            """42.Materials["[0]"]""",
            """42.Materials["Finish"]"""
        ], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Describe_VariantsWithSameNameWithoutNameOrWithLineBreak_HavePathsWithIndexes(CancellationToken cancellationToken)
    {
        // Act
        var variants = await GetItemsAsync("42.Repeated", cancellationToken);

        // Assert
        await Assert.That(variants.Select(static variant => variant.Path)).IsEquivalentTo(["42.Repeated[0]", "42.Repeated[\"Cavity\"]", "42.Repeated[2]", "42.Repeated[3]", "42.Repeated[4]"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("42.Materials")]
    [Arguments("42.Repeated")]
    [Arguments("42.Walls")]
    [Arguments("42.Walls[\"Existing.Phase[1]\"]")]
    public async Task Open_PathOfItem_ReturnsSameItemWithSamePath(string path, CancellationToken cancellationToken)
    {
        // Arrange
        var items = await GetItemsAsync(path, cancellationToken);

        // Act
        var itemsByPath = await Task.WhenAll(items.Select(item => _client.OpenAsync(item.Path, cancellationToken)));
        var itemsByIndex = await Task.WhenAll(items.Select((_, index) => _client.OpenAsync($"{path}[{index}]", cancellationToken)));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(itemsByPath.Select(static item => (item.Path, item.Name))).IsEquivalentTo(items.Select(static item => (item.Path, item.Name)), CollectionOrdering.Matching);
            await Assert.That(itemsByIndex.Select(static item => (item.Path, item.Name))).IsEquivalentTo(items.Select(static item => (item.Path, item.Name)), CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments("42.Walls[0]")]
    [Arguments("42.Walls[\"Existing.Phase[1]\"]")]
    public async Task Describe_ItemsInVariant_HavePathsWithItsNameAndTheirIndexes(string path, CancellationToken cancellationToken)
    {
        // Act
        var items = await GetItemsAsync(path, cancellationToken);

        // Assert
        await Assert.That(items.Select(static item => item.Path)).IsEquivalentTo(["42.Walls[\"Existing.Phase[1]\"][0]", "42.Walls[\"Existing.Phase[1]\"][1]"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Read_VariantByIndex_OpensValueWithNameInPath(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.OpenAsync("42", cancellationToken);

        // Act
        var members = await _client.ReadAsync(wall.ObjectId, ["Walls[1]"], cancellationToken);
        var value = await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [((CollectionValue)members[0].Value!).ObjectId] }, cancellationToken));

        // Assert
        await Assert.That(value.Objects[0].Path).IsEqualTo("42.Walls[\"New\"]");
    }

    private async Task<IReadOnlyList<InspectedObject>> GetItemsAsync(string path, CancellationToken cancellationToken)
    {
        var collection = await _client.OpenAsync(path, cancellationToken);
        var items = await _client.SendAsync(inspection => inspection.GetItemsAsync(new GetItemsRequest { ObjectId = collection.ObjectId }, cancellationToken));

        return (await _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = items.ObjectIds }, cancellationToken))).Objects;
    }
}
