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
using RevitLookup.Contracts.Tree;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Tree;

internal sealed class TreeDocumentTests : IDisposable
{
    private readonly TreeClient _client = new();

    [After(Test)]
    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task GetChildren_Category_SortsGroupsByName(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);

        // Act
        var groups = await _client.GetGroupsAsync(TreeGrouping.Category, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(groups.GetTexts()).IsEquivalentTo(["Doors | 1", "Levels | 2", "Walls | 4", "No category | 1"], CollectionOrdering.Matching).Because("a group shows the number of its elements without their types");
            await Assert.That(groups.Select(static row => row.ChildCount)).IsEquivalentTo(new int?[] { 1, 2, 2, 1 }, CollectionOrdering.Matching).Because("the walls have two types");
            await Assert.That(groups.Select(static row => row.ObjectId)).ContainsOnly(static objectId => objectId is null);
        }
    }

    [Test]
    public async Task GetChildren_Level_SortsGroupsByElevation(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);

        // Act
        var groups = await _client.GetGroupsAsync(TreeGrouping.Level, cancellationToken);
        var groundFloor = await _client.GetChildrenAsync(groups[0], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(groups.Select(static row => row.Name)).IsEquivalentTo(["Ground floor", "Roof", "No level"], CollectionOrdering.Matching);
            await Assert.That(groundFloor.Rows.Select(static row => row.Name)).IsEquivalentTo(["Doors", "Walls"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task GetChildren_Class_ContainsElementTypes(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);

        // Act
        var groups = await _client.GetGroupsAsync(TreeGrouping.Class, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(groups.Select(static row => row.Name)).IsEquivalentTo(["SampleElement", "SampleLevel", "SampleWall", "SampleWallType"], CollectionOrdering.Matching);
            await Assert.That(groups[3].Description).IsEqualTo("2");
        }
    }

    [Test]
    public async Task GetChildren_UnknownGrouping_GroupsByCategory(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);

        // Act
        var groups = await _client.GetGroupsAsync(TreeGrouping.UnknownFutureValue, cancellationToken);

        // Assert
        await Assert.That(groups[0].Name).IsEqualTo("Doors");
    }

    [Test]
    public async Task GetChildren_ActiveView_IsFirstRowWithTitle(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        _client.Document.ActiveView = _client.Document.Add(new SampleView { Id = 501, Name = "Level 1", Category = "Views", VisibleElements = [202, 301, 999] });

        // Act
        var groups = await _client.GetGroupsAsync(TreeGrouping.Level, cancellationToken);
        var view = await _client.GetChildrenAsync(groups[0], cancellationToken);
        var walls = await _client.GetChildrenAsync(view.Rows[1], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(groups[0]).IsEqualTo(new TreeRow { RowId = groups[0].RowId, Name = "Floor Plan: Level 1", Description = "Active view", ObjectId = groups[0].ObjectId, HasChildren = true });
            await Assert.That(view.Rows.GetTexts()).IsEquivalentTo(["Doors | 1", "Walls | 1"], CollectionOrdering.Matching).Because("the view shows one door and one wall");
            await Assert.That(walls.Rows.GetTexts()).IsEquivalentTo([$"{SampleBuilding.BrickTypeName} | 1"]);
        }
    }

    [Test]
    [Arguments(TreeGrouping.Category)]
    [Arguments(TreeGrouping.Level)]
    [Arguments(TreeGrouping.Class)]
    public async Task GetChildren_ElementInViewAndGroup_HasDifferentRowIds(TreeGrouping grouping, CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        _client.Document.ActiveView = _client.Document.Add(new SampleView { Id = 501, Name = "Level 1", Category = "Views", VisibleElements = [301] });

        // Act
        var rows = new List<TreeRow>(await _client.GetRootsAsync(grouping, cancellationToken));
        for (var index = 0; index < rows.Count; index++)
        {
            if (rows[index].HasChildren)
            {
                rows.AddRange((await _client.GetChildrenAsync(rows[index], cancellationToken)).Rows);
            }
        }

        // Assert
        await Assert.That(rows.Select(static row => row.RowId)).HasDistinctItems();
        await Assert.That(rows.Count(static row => row.Name == "Door 1")).IsEqualTo(2).Because("the active view and its group contain the door");
    }

    [Test]
    public async Task GetChildren_GroupWithOneElement_HasNumberOfChildrenUnlikeActiveView(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        _client.Document.ActiveView = _client.Document.Add(new SampleView { Id = 501, Name = "Level 1", Category = "Views", VisibleElements = [202, 301] });

        // Act
        var groups = await _client.GetGroupsAsync(TreeGrouping.Category, cancellationToken);
        var doors = groups.Single(static row => row.Name == "Doors");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That((doors.HasChildren, doors.ChildCount)).IsEqualTo((true, 1));
            await Assert.That((groups[0].HasChildren, groups[0].ChildCount)).IsEqualTo((true, null)).Because("the number of the groups requires a pass over the visible elements");
        }
    }

    [Test]
    public async Task GetChildren_ViewWithoutElements_HasNoChildren(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.ActiveView = _client.Document.Add(new SampleView { Id = 501, Name = "Wall schedule", Category = "Schedules" });

        // Act
        var groups = await _client.GetGroupsAsync(TreeGrouping.Category, cancellationToken);

        // Assert
        await Assert.That((groups[0].HasChildren, groups[0].ChildCount)).IsEqualTo((false, 0));
    }

    [Test]
    public async Task GetChildren_ChangedDocument_ReadsOnlyChangedElements(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        await _client.GetGroupsAsync(TreeGrouping.Category, cancellationToken);
        _client.Elements.ReadElements.Clear();

        _client.Document.Elements.Remove(301);
        _client.Document.Elements[401].Category = "Project Information";
        _client.Document.Add(new SampleElement { Id = 501, Name = "Grid A", Category = "Grids" });

        // Act
        _client.Elements.Change(_client.Document, 301, 401, 501);
        var groups = await _client.GetGroupsAsync(TreeGrouping.Category, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(groups.Select(static row => row.Name)).IsEquivalentTo(["Grids", "Levels", "Project Information", "Walls"], CollectionOrdering.Matching);
            await Assert.That(_client.Elements.ReadElements).IsEquivalentTo([301L, 401L, 501L]);
        }
    }

    [Test]
    public async Task GetChildren_LongRead_LetsRevitProcessInput(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        _client.Elements.ReadTime = TimeSpan.FromMilliseconds(20);
        var roots = await _client.GetRootsAsync(TreeGrouping.Category, cancellationToken);

        // Act
        var response = _client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = roots[0].RowId, Skip = 0, Take = 100 }, cancellationToken);
        _client.Connection.RevitThread.RunIdle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_client.Elements.ReadElements.Count).IsEqualTo(2).Because("a third element exceeds the time slice of 50 ms");
            await Assert.That(response.IsCompleted).IsFalse();
        }

        await _client.Connection.CompleteAsync(response);
    }

    [Test]
    public async Task GetChildren_AfterCanceledRequest_ContinuesWithRemainingElements(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        _client.Elements.ReadTime = TimeSpan.FromMilliseconds(20);
        var roots = await _client.GetRootsAsync(TreeGrouping.Category, cancellationToken);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Act
        var canceledResponse = _client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = roots[0].RowId, Skip = 0, Take = 100 }, cancellation.Token);
        _client.Connection.RevitThread.RunIdle();
        await cancellation.CancelAsync();
        var groups = await _client.GetGroupsAsync(TreeGrouping.Category, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(async () => await canceledResponse).Throws<OperationCanceledException>();
            await Assert.That(groups[2].Description).IsEqualTo("4");
            await Assert.That(_client.Elements.ReadElements).IsEquivalentTo(_client.Document.Elements.Keys).Because("no element was read twice");
        }
    }
}
