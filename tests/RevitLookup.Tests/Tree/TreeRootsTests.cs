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

using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Tree;
using RevitLookup.Tests.Inspection.Model;
using TUnit.Assertions.Enums;

namespace RevitLookup.Tests.Tree;

internal sealed class TreeRootsTests : IDisposable
{
    private readonly TreeClient _client = new();

    [After(Test)]
    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task GetRoots_Category_SortsGroupsByNameBeforeRevit(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);

        // Act
        var roots = await _client.GetRootsAsync(TreeGrouping.Category, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(roots.GetTexts()).IsEquivalentTo(["Doors | 1", "Levels | 2", "Walls | 4", "No category | 1", "Autodesk Revit 2027"], CollectionOrdering.Matching).Because("a group shows the number of its elements without their types");
            await Assert.That(roots.Select(static row => row.ChildCount)).IsEquivalentTo([1, 2, 2, 1, 4], CollectionOrdering.Matching).Because("the walls have two types");
            await Assert.That(roots.Take(4).Select(static row => row.ObjectId)).ContainsOnly(static objectId => objectId is null);
            await Assert.That(roots[^1].ObjectId).IsNotNull();
        }
    }

    [Test]
    public async Task GetRoots_Level_SortsGroupsByElevation(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);

        // Act
        var roots = await _client.GetRootsAsync(TreeGrouping.Level, cancellationToken);
        var groundFloor = await _client.GetChildrenAsync(roots[0], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(roots.Select(static row => row.Name)).IsEquivalentTo(["Ground floor", "Roof", "No level", "Autodesk Revit 2027"], CollectionOrdering.Matching);
            await Assert.That(groundFloor.Rows.Select(static row => row.Name)).IsEquivalentTo(["Doors", "Walls"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task GetRoots_Class_ContainsElementTypes(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);

        // Act
        var roots = await _client.GetRootsAsync(TreeGrouping.Class, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(roots.Select(static row => row.Name)).IsEquivalentTo(["SampleElement", "SampleLevel", "SampleWall", "SampleWallType", "Autodesk Revit 2027"], CollectionOrdering.Matching);
            await Assert.That(roots[3].Description).IsEqualTo("2");
        }
    }

    [Test]
    public async Task GetRoots_UnknownGrouping_GroupsByCategory(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);

        // Act
        var roots = await _client.GetRootsAsync(TreeGrouping.UnknownFutureValue, cancellationToken);

        // Assert
        await Assert.That(roots[0].Name).IsEqualTo("Doors");
    }

    [Test]
    public async Task GetRoots_ActiveView_IsFirstRow(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        _client.Document.ActiveView = _client.Document.Add(new SampleView { Id = 501, Name = "Level 1", Category = "Views", VisibleElements = [202, 301, 999] });

        // Act
        var roots = await _client.GetRootsAsync(TreeGrouping.Level, cancellationToken);
        var view = await _client.GetChildrenAsync(roots[0], cancellationToken);
        var walls = await _client.GetChildrenAsync(view.Rows[1], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(roots[0]).IsEqualTo(new TreeRow { RowId = roots[0].RowId, Name = "Level 1", Description = "Active view", ObjectId = roots[0].ObjectId, ChildCount = 1 });
            await Assert.That(view.Rows.GetTexts()).IsEquivalentTo(["Doors | 1", "Walls | 1"], CollectionOrdering.Matching).Because("the view shows one door and one wall");
            await Assert.That(walls.Rows.GetTexts()).IsEquivalentTo([$"{SampleBuilding.BrickTypeName} | 1"]);
        }
    }

    [Test]
    public async Task GetRoots_ViewWithoutElements_HasNoChildren(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.ActiveView = _client.Document.Add(new SampleView { Id = 501, Name = "Wall schedule", Category = "Schedules" });

        // Act
        var roots = await _client.GetRootsAsync(TreeGrouping.Category, cancellationToken);

        // Assert
        await Assert.That(roots[0].ChildCount).IsEqualTo(0);
    }

    [Test]
    public async Task GetRoots_SeveralDocuments_ReturnsOneRowForEachDocument(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        var secondDocument = _client.Connection.Model.OpenDocument("d:2");
        secondDocument.Add(new SampleElement { Id = 1, Name = "Grid A", Category = "Grids" });

        // Act
        var roots = await _client.GetRootsAsync(TreeGrouping.Category, cancellationToken);
        var readElementCount = _client.Elements.ReadElements.Count;
        var secondRoots = await _client.GetChildrenAsync(roots[1], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(roots.Select(static row => row.Name)).IsEquivalentTo(["d:1.rvt", "d:2.rvt", "Autodesk Revit 2027"], CollectionOrdering.Matching);
            await Assert.That(readElementCount).IsEqualTo(0).Because("the client requested the elements of no document");
            await Assert.That(secondRoots.Rows.Select(static row => row.Name)).IsEquivalentTo(["Grids"]);
        }
    }

    [Test]
    public async Task GetRoots_NoDocument_ReturnsOnlyRevit(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Connection.Model.CloseDocument(_client.Document);

        // Act
        var roots = await _client.GetRootsAsync(TreeGrouping.Category, cancellationToken);

        // Assert
        await Assert.That(roots.Select(static row => row.Name)).IsEquivalentTo(["Autodesk Revit 2027"]);
    }

    [Test]
    public async Task GetRoots_ChangedDocument_ReadsOnlyChangedElements(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        await _client.GetRootsAsync(TreeGrouping.Category, cancellationToken);
        _client.Elements.ReadElements.Clear();

        _client.Document.Elements.Remove(301);
        _client.Document.Elements[401].Category = "Project Information";
        _client.Document.Add(new SampleElement { Id = 501, Name = "Grid A", Category = "Grids" });

        // Act
        _client.Elements.Change(_client.Document, 301, 401, 501);
        var roots = await _client.GetRootsAsync(TreeGrouping.Category, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(roots.Select(static row => row.Name)).IsEquivalentTo(["Grids", "Levels", "Project Information", "Walls", "Autodesk Revit 2027"], CollectionOrdering.Matching);
            await Assert.That(_client.Elements.ReadElements).IsEquivalentTo([301L, 401L, 501L]);
        }
    }

    [Test]
    public async Task GetRoots_LongRead_LetsRevitProcessInput(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        _client.Elements.ReadTime = TimeSpan.FromMilliseconds(20);

        // Act
        var response = _client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, cancellationToken);
        _client.Connection.RevitThread.RunIdle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_client.Elements.ReadElements.Count).IsEqualTo(2).Because("a third element exceeds the portion of 50 ms");
            await Assert.That(response.IsCompleted).IsFalse();
        }

        await _client.Connection.CompleteAsync(response);
    }

    [Test]
    public async Task GetRoots_AfterCanceledRequest_ContinuesWithRemainingElements(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        _client.Elements.ReadTime = TimeSpan.FromMilliseconds(20);
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Act
        var canceledResponse = _client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, cancellation.Token);
        _client.Connection.RevitThread.RunIdle();
        await cancellation.CancelAsync();
        var roots = await _client.GetRootsAsync(TreeGrouping.Category, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(async () => await canceledResponse).Throws<OperationCanceledException>();
            await Assert.That(roots[2].Description).IsEqualTo("4");
            await Assert.That(_client.Elements.ReadElements).IsEquivalentTo(_client.Document.Elements.Keys).Because("no element was read twice");
        }
    }

    [Test]
    public async Task GetRoots_DocumentClosedDuringRead_ThrowsDocumentClosed(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        _client.Elements.ReadTime = TimeSpan.FromMilliseconds(20);

        // Act
        var response = _client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, cancellationToken);
        _client.Connection.RevitThread.RunIdle();
        _client.Connection.Model.CloseDocument(_client.Document);
        _client.Connection.RevitThread.RunAll();

        // Assert
        var exception = await Assert.That(async () => await response).Throws<ContractException>();
        await Assert.That(exception!.Error).IsTypeOf<DocumentClosedError>();
    }
}
