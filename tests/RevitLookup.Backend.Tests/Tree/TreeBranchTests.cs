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

using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Tree;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Tree;

internal sealed class TreeBranchTests : IDisposable
{
    private readonly TreeClient _client = new();

    [Before(Test)]
    public void AddElements()
    {
        SampleBuilding.AddTo(_client.Document);
        _client.Document.Add(new SampleElement { Id = 205, Name = "Wall opening", Category = "Walls" });
        _client.Document.ActiveView = _client.Document.Add(new SampleView { Id = 501, Name = "Level 1", Category = "Views", VisibleElements = [201] });
    }

    [After(Test)]
    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    [Arguments(TreeGrouping.Category, "203", "d:1.rvt", "Walls", SampleBuilding.BrickTypeName, "203")]
    [Arguments(TreeGrouping.Category, "205", "d:1.rvt", "Walls", "Wall opening")]
    [Arguments(TreeGrouping.Category, "401", "d:1.rvt", "No category", "Project information")]
    [Arguments(TreeGrouping.Level, "203", "d:1.rvt", "Roof", "Walls", SampleBuilding.BrickTypeName, "203")]
    [Arguments(TreeGrouping.Class, "203", "d:1.rvt", "SampleWall", SampleBuilding.BrickTypeName, "203")]
    [Arguments(TreeGrouping.Class, "102", "d:1.rvt", "SampleWallType", "Curtain Wall")]
    [Arguments(TreeGrouping.UnknownFutureValue, "301", "d:1.rvt", "Doors", "Door 1")]
    [Arguments(TreeGrouping.Category, "501", "d:1.rvt", "Floor Plan: Level 1")]
    [Arguments(TreeGrouping.Category, "Document", "d:1.rvt")]
    public async Task GetBranches_ObjectWithRow_ReturnsPlacesOfItsRows(TreeGrouping grouping, string path, params string[] expectedNames)
    {
        // Arrange
        var cancellationToken = TestContext.Current!.Execution.CancellationToken;
        var openObject = await _client.Connection.OpenAsync(path, cancellationToken);

        // Act
        var branch = await _client.GetBranchAsync(openObject.ObjectId, grouping, cancellationToken);
        var rows = await _client.ReadBranchAsync(branch, grouping, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo(expectedNames, CollectionOrdering.Matching);
            await Assert.That(branch.Select(static row => row.RowId)).IsEquivalentTo(rows.Select(static row => row.RowId), CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments("201.GetGeometryObjectFromReference()", "201")]
    [Arguments("201.GlobalPoint", "201")]
    [Arguments("Document.Settings.Categories[3]", "d:1.rvt")]
    public async Task GetBranches_ObjectWithoutRow_ReturnsItsOwner(string path, string expectedName, CancellationToken cancellationToken)
    {
        // Arrange
        var objectId = _client.Connection.Objects.Registry.Add(new InspectedSource<SampleDocument>(new SampleLayer("Face", width: 0), _client.Document, path));

        // Act
        var branch = await _client.GetBranchAsync(objectId, TreeGrouping.Category, cancellationToken);
        var rows = await _client.ReadBranchAsync(branch, TreeGrouping.Category, cancellationToken);

        // Assert
        await Assert.That(rows[^1].Name).IsEqualTo(expectedName);
    }

    [Test]
    [Arguments("Revit", "Autodesk Revit 2027")]
    [Arguments("Application.Documents", "Autodesk Revit 2027", "Application")]
    [Arguments("Ribbon[\"Structure\"][\"Build\"][\"Wall\"].Text", "Autodesk Revit 2027", "UI components", "Structure", "Build", "Wall")]
    [Arguments("Rules[\"Unused materials\"]", "Autodesk Revit 2027", "Performance adviser", "Unused materials")]
    public async Task GetBranches_ObjectOfRevit_ReturnsPlacesAfterDocuments(string path, params string[] expectedNames)
    {
        // Arrange
        var cancellationToken = TestContext.Current!.Execution.CancellationToken;
        _client.Connection.Model.OpenDocument("d:2");
        var objectId = _client.Connection.Objects.Registry.Add(new InspectedSource<SampleDocument>(new SampleLayer("Value", width: 0), _client.Document, path));

        // Act
        var branch = await _client.GetBranchAsync(objectId, TreeGrouping.Category, cancellationToken);
        var rows = await _client.ReadBranchAsync(branch, TreeGrouping.Category, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(branch[0].Index).IsEqualTo(2).Because("two documents are before Revit");
            await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo(expectedNames, CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task GetBranches_ElementOfSecondDocument_ReturnsItsPlaceInThisDocument(CancellationToken cancellationToken)
    {
        // Arrange
        var secondDocument = _client.Connection.Model.OpenDocument("d:2");
        secondDocument.Add(new SampleElement { Id = 201, Name = "Grid A", Category = "Grids" });
        var grid = await _client.Connection.OpenAsync("201", cancellationToken, "d:2");

        // Act
        var branch = await _client.GetBranchAsync(grid.ObjectId, TreeGrouping.Category, cancellationToken);
        var rows = await _client.ReadBranchAsync(branch, TreeGrouping.Category, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo(["d:2.rvt", "Grids", "Grid A"], CollectionOrdering.Matching);
            await Assert.That(branch.Select(static row => row.Index)).IsEquivalentTo([1, 0, 0], CollectionOrdering.Matching).Because("the second document has no active view");
        }
    }

    [Test]
    [Arguments("d:3", "201")]
    [Arguments("d:3", "Document")]
    [Arguments("d:4", "201")]
    public async Task GetBranches_ObjectOfLinkedDocument_ReturnsLinkInOpenDocument(string documentId, string path, CancellationToken cancellationToken)
    {
        // Arrange
        var structure = _client.Connection.Model.OpenLink(_client.Document, linkId: 601, "d:3");
        structure.Add(new SampleWall { Id = 201, Name = "Linked wall", Category = "Walls" });
        _client.Connection.Model.OpenLink(structure, linkId: 602, "d:4").Add(new SampleWall { Id = 201, Name = "Wall of nested link", Category = "Walls" });
        (_client.Document.Elements[601].Name, _client.Document.Elements[601].Category) = ("Structure.rvt", "RVT Links");
        var openObject = await _client.Connection.OpenAsync(path, cancellationToken, documentId);

        // Act
        var branch = await _client.GetBranchAsync(openObject.ObjectId, TreeGrouping.Category, cancellationToken);
        var rows = await _client.ReadBranchAsync(branch, TreeGrouping.Category, cancellationToken);

        // Assert
        await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo(["d:1.rvt", "RVT Links", "Structure.rvt"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetBranches_LinkedDocumentWithoutLink_IsEmpty(CancellationToken cancellationToken)
    {
        // Arrange
        var linkedDocument = new SampleDocument("d:3");
        var linkedWall = linkedDocument.Add(new SampleWall { Id = 201, Name = "Linked wall", Category = "Walls" });
        var objectId = _client.Connection.Objects.Registry.Add(new InspectedSource<SampleDocument>(linkedWall, linkedDocument, "201"));

        // Act
        var branch = await _client.GetBranchAsync(objectId, TreeGrouping.Category, cancellationToken);

        // Assert
        await Assert.That(branch).IsEmpty();
    }

    [Test]
    [Arguments(TreeGrouping.Category, "101", "d:1.rvt", "Walls", SampleBuilding.BrickTypeName)]
    [Arguments(TreeGrouping.Level, "101", "d:1.rvt", "Ground floor", "Walls", SampleBuilding.BrickTypeName)]
    [Arguments(TreeGrouping.Level, "102", "d:1.rvt", "Roof", "Walls", "Curtain Wall")]
    public async Task GetBranches_ElementType_ReturnsFirstGroupWithItsElements(TreeGrouping grouping, string path, params string[] expectedNames)
    {
        // Arrange
        var cancellationToken = TestContext.Current!.Execution.CancellationToken;
        var elementType = await _client.Connection.OpenAsync(path, cancellationToken);

        // Act
        var branch = await _client.GetBranchAsync(elementType.ObjectId, grouping, cancellationToken);
        var rows = await _client.ReadBranchAsync(branch, grouping, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo(expectedNames, CollectionOrdering.Matching);
            await Assert.That(branch.Select(static row => row.RowId)).IsEquivalentTo(rows.Select(static row => row.RowId), CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments("101")]
    [Arguments("103")]
    public async Task GetBranches_TypesWithSameName_ReturnsTheirCommonGroup(string path, CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWallType { Id = 103, Name = SampleBuilding.BrickTypeName, Category = "Walls" });
        _client.Document.Add(new SampleWall { Id = 208, Name = SampleBuilding.BrickTypeName, Category = "Walls", TypeId = 103 });
        var wallType = await _client.Connection.OpenAsync(path, cancellationToken);

        // Act
        var branch = await _client.GetBranchAsync(wallType.ObjectId, TreeGrouping.Category, cancellationToken);
        var rows = await _client.ReadBranchAsync(branch, TreeGrouping.Category, cancellationToken);

        // Assert
        await Assert.That(rows.GetTexts().LastOrDefault()).IsEqualTo($"{SampleBuilding.BrickTypeName} | 4");
    }

    [Test]
    public async Task GetBranches_ElementTypeWithoutElements_IsEmpty(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleWallType { Id = 103, Name = SampleBuilding.BrickTypeName, Category = "Walls" });
        var wallType = await _client.Connection.OpenAsync("103", cancellationToken);

        // Act
        var branch = await _client.GetBranchAsync(wallType.ObjectId, TreeGrouping.Category, cancellationToken);

        // Assert
        await Assert.That(branch).IsEmpty().Because("the group with the same name contains the elements of another type");
    }

    [Test]
    public async Task GetBranches_ValueOfEvent_IsEmpty(CancellationToken cancellationToken)
    {
        // Arrange
        var objectId = _client.Connection.Objects.Registry.Add(new InspectedSource<SampleDocument>(new SampleLayer("Value", width: 0), _client.Document, "ViewActivated.Status"));

        // Act
        var branch = await _client.GetBranchAsync(objectId, TreeGrouping.Category, cancellationToken);

        // Assert
        await Assert.That(branch).IsEmpty();
    }

    [Test]
    public async Task GetBranches_DeletedElementBetweenOthers_ReturnsBranchOfEachObject(CancellationToken cancellationToken)
    {
        // Arrange
        var door = await _client.Connection.OpenAsync("301", cancellationToken);
        var wall = await _client.Connection.OpenAsync("201", cancellationToken);
        var document = await _client.Connection.OpenAsync("Document", cancellationToken);
        _client.Document.Elements.Remove(201);

        // Act
        var branches = await _client.GetBranchesAsync([door.ObjectId, wall.ObjectId, document.ObjectId], TreeGrouping.Category, cancellationToken);
        var rowsOfDoor = await _client.ReadBranchAsync(branches[0].Rows, TreeGrouping.Category, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(branches).Count().IsEqualTo(3);
            await Assert.That(rowsOfDoor[^1].Name).IsEqualTo("Door 1");
            await Assert.That(branches[1].Rows).IsEmpty();
            await Assert.That(branches[2].Rows).HasSingleItem();
        }
    }

    [Test]
    public async Task GetBranches_ObjectOfClosedDocument_IsEmpty(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.Connection.OpenAsync("201", cancellationToken);
        _client.Connection.Model.CloseDocument(_client.Document);

        // Act
        var branch = await _client.GetBranchAsync(wall.ObjectId, TreeGrouping.Category, cancellationToken);

        // Assert
        await Assert.That(branch).IsEmpty();
    }

    [Test]
    public async Task GetBranches_ReleasedObject_ThrowsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.Connection.OpenAsync("201", cancellationToken);

        // Act
        var response = _client.GetBranchesAsync([wall.ObjectId, "o:unknown"], TreeGrouping.Category, cancellationToken);

        // Assert
        var exception = await Assert.That(async () => await response).Throws<ContractException>();
        await Assert.That(exception!.Error).IsTypeOf<NotFoundError>();
    }

    [Test]
    public async Task GetBranches_ChangedCategory_ReturnsNewPlace(CancellationToken cancellationToken)
    {
        // Arrange
        var door = await _client.Connection.OpenAsync("301", cancellationToken);
        await _client.GetBranchAsync(door.ObjectId, TreeGrouping.Category, cancellationToken);
        _client.Document.Elements[301].Category = "Windows";
        _client.Elements.ReadElements.Clear();

        // Act
        _client.Elements.Change(_client.Document, 301);
        var branch = await _client.GetBranchAsync(door.ObjectId, TreeGrouping.Category, cancellationToken);
        var rows = await _client.ReadBranchAsync(branch, TreeGrouping.Category, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo(["d:1.rvt", "Windows", "Door 1"], CollectionOrdering.Matching);
            await Assert.That(_client.Elements.ReadElements).IsEquivalentTo([301L]).Because("the index reads only the changed element");
        }
    }

    [Test]
    public async Task GetBranches_FirstRequest_LetsRevitProcessInput(CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await _client.Connection.OpenAsync("201", cancellationToken);
        _client.Elements.ReadTime = TimeSpan.FromMilliseconds(20);

        // Act
        var response = _client.Tree.GetBranchesAsync(new GetBranchesRequest { ObjectIds = [wall.ObjectId], Grouping = TreeGrouping.Category }, cancellationToken);
        _client.Connection.RevitThread.RunIdle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_client.Elements.ReadElements.Count).IsEqualTo(2).Because("a third element exceeds the time slice of 50 ms");
            await Assert.That(response.IsCompleted).IsFalse();
        }

        await _client.Connection.CompleteAsync(response);
    }
}
