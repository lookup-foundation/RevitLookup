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

using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Tree;

internal sealed class TreeObjectsTests : IDisposable
{
    private readonly TreeClient _client = new();

    [Before(Test)]
    public void AddElements()
    {
        SampleBuilding.AddTo(_client.Document);
        _client.Document.Add(new SampleElement { Id = 205, Name = "Wall opening", Category = "Walls" });
        _client.Document.ActiveView = _client.Document.Add(new SampleView { Id = 501, Name = "Level 1", Category = "Views", VisibleElements = [201, 204, 301] });
    }

    [After(Test)]
    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    [Arguments(TreeGrouping.Category, "Walls", "204", "201", "202", "203", "205")]
    [Arguments(TreeGrouping.Level, "Ground floor", "301", "201", "202")]
    [Arguments(TreeGrouping.Class, "SampleWallType", "102", "101")]
    public async Task GetObjects_Group_ReturnsElementsInOrderOfTree(TreeGrouping grouping, string name, params string[] expectedPaths)
    {
        // Arrange
        var cancellationToken = TestContext.Current!.Execution.CancellationToken;
        var groups = await _client.GetGroupsAsync(grouping, cancellationToken);

        // Act
        var result = await _client.GetObjectsAsync(groups.Single(row => row.Name == name).RowId, cancellationToken);
        var paths = await ReadPathsAsync(result.ObjectIds, cancellationToken);

        // Assert
        await Assert.That(paths).IsEquivalentTo(expectedPaths, CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetObjects_Category_ReturnsItsTypesWithNumberOfElements(CancellationToken cancellationToken)
    {
        // Arrange
        var groups = await _client.GetGroupsAsync(TreeGrouping.Category, cancellationToken);
        var walls = groups.Single(static row => row.Name == "Walls");
        var children = await _client.GetChildrenAsync(walls, cancellationToken);

        // Act
        var result = await _client.GetObjectsAsync(walls.RowId, cancellationToken);

        // Assert
        await Assert.That(result.Groups).IsEquivalentTo(
        [
            new ObjectGroup { RowId = children.Rows[0].RowId, Name = "Curtain Wall", ObjectCount = 1 },
            new ObjectGroup { RowId = children.Rows[1].RowId, Name = SampleBuilding.BrickTypeName, ObjectCount = 3 }
        ], CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetObjects_CategoryOfActiveView_ReturnsVisibleElements(CancellationToken cancellationToken)
    {
        // Arrange
        var documentRows = await _client.GetGroupsAsync(TreeGrouping.Category, cancellationToken);
        var categories = await _client.GetChildrenAsync(documentRows[0], cancellationToken);

        // Act
        var result = await _client.GetObjectsAsync(categories.Rows.Single(static row => row.Name == "Walls").RowId, cancellationToken);
        var paths = await ReadPathsAsync(result.ObjectIds, cancellationToken);

        // Assert
        await Assert.That(paths).IsEquivalentTo(["204", "201"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetObjects_GroupOfRevit_ReturnsItsObjects(CancellationToken cancellationToken)
    {
        // Arrange
        var roots = await _client.GetRootsAsync(TreeGrouping.Category, cancellationToken);
        var groups = await _client.GetChildrenAsync(roots[^1], cancellationToken);
        var commands = groups.Rows.Single(static row => row.Name == "Commands");

        // Act
        var result = await _client.GetObjectsAsync(commands.RowId, cancellationToken);

        // Assert
        await Assert.That(result.ObjectIds).Count().IsEqualTo(commands.ChildCount!.Value);
    }

    [Test]
    public async Task GetObjects_DeletedElement_IsAbsentInObjectsAndNumber(CancellationToken cancellationToken)
    {
        // Arrange
        var groups = await _client.GetGroupsAsync(TreeGrouping.Category, cancellationToken);
        _client.Document.Elements.Remove(202);

        // Act
        var result = await _client.GetObjectsAsync(groups.Single(static row => row.Name == "Walls").RowId, cancellationToken);
        var paths = await ReadPathsAsync(result.ObjectIds, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(paths).IsEquivalentTo(["204", "201", "203", "205"], CollectionOrdering.Matching);
            await Assert.That(result.Groups.Select(static group => group.ObjectCount)).IsEquivalentTo([1, 2], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task GetObjects_FoundElementTypes_ReturnsEachType(CancellationToken cancellationToken)
    {
        // Arrange
        var rows = await _client.FindAsync("wall", cancellationToken);

        // Act
        var result = await _client.GetObjectsAsync(rows.Rows.Single(static row => row.Name == "Element types").RowId, cancellationToken);
        var paths = await ReadPathsAsync(result.ObjectIds, cancellationToken);

        // Assert
        await Assert.That(paths).IsEquivalentTo(["102"]);
    }

    [Test]
    [Arguments("group/d:1/Category/Unknown")]
    [Arguments("group/d:1/Category")]
    [Arguments("document/d:1/Category")]
    [Arguments("unknown")]
    public async Task GetObjects_RowWithoutGroupedObjects_ThrowsNotFound(string rowId, CancellationToken cancellationToken)
    {
        // Act
        var response = _client.GetObjectsAsync(rowId, cancellationToken);

        // Assert
        var exception = await Assert.That(async () => await response).Throws<ContractException>();
        await Assert.That(exception!.Error).IsTypeOf<NotFoundError>();
    }

    private async Task<IReadOnlyList<string>> ReadPathsAsync(IReadOnlyList<string> objectIds, CancellationToken cancellationToken)
    {
        var descriptions = await _client.Connection.CompleteAsync(_client.Connection.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = objectIds }, cancellationToken));

        return [..descriptions.Objects.Select(static item => item.Path)];
    }
}
