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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Search;
using RevitLookup.Contracts.Tree;
using RevitLookup.Playground.Revit.Editing;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Revit.Tests.Tree;

internal sealed class EmulatedTreeTests
{
    [Test]
    public async Task GetRoots_TwoDocuments_ReturnsOneRowForEach(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        connection.Addin.Revit.OpenDocument(ModelSize.Empty);

        // Act
        var roots = await connection.Client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, cancellationToken);
        var documents = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [..roots.Rows.Take(2).Select(static row => row.ObjectId!)] }, cancellationToken);
        var projectRows = await connection.GetGroupsAsync(cancellationToken, documentIndex: 1);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(roots.Rows.Select(static row => row.Name)).IsEquivalentTo(["Snowdon Towers Sample Architectural.rvt", "Project1", "Autodesk Revit 2027"], CollectionOrdering.Matching);
            await Assert.That(documents.Objects.Select(static document => document.Path)).IsEquivalentTo(["Document", "Document"]);
            await Assert.That(projectRows[0].Name).IsEqualTo("Floor Plan: Level 1");
            await Assert.That(projectRows.Single(static row => row.Name == "Levels").Description).IsEqualTo("2");
        }
    }

    [Test]
    public async Task GetChildren_Document_StartsWithActiveView(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var rows = await connection.GetGroupsAsync(cancellationToken);
        var views = await connection.GetChildrenAsync("Views", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rows[0].Name).IsEqualTo("Floor Plan: Level 1");
            await Assert.That(rows[0].Description).IsEqualTo("Active view");
            await Assert.That(rows.Single(static row => row.Name == "Walls").Description).IsEqualTo("412");
            await Assert.That(rows.Single(static row => row.Name == "Curtain Panels").Description).IsEqualTo("1,567");
            await Assert.That(rows[^1].Name).IsEqualTo("Windows");
            await Assert.That(views.Select(static row => row.Name)).ContainsOnly(static name => name.StartsWith("Floor Plan: ", StringComparison.Ordinal));
        }
    }

    [Test]
    [Arguments(TreeGrouping.Category)]
    [Arguments(TreeGrouping.Level)]
    [Arguments(TreeGrouping.Class)]
    public async Task GetChildren_WholeTree_HasUniqueRowsForAllElements(TreeGrouping grouping, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var document = connection.Addin.Revit.Session.ActiveDocument!;
        var roots = await connection.Client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = grouping }, cancellationToken);

        // Act
        var rows = new List<TreeRow>(roots.Rows);
        for (var index = 0; index < rows.Count; index++)
        {
            if (rows[index].ChildCount > 0)
            {
                var children = await connection.Client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = rows[index].RowId, Skip = 0, Take = int.MaxValue }, cancellationToken);
                rows.AddRange(children.Rows);
            }
        }

        // Assert
        var elementCount = grouping is TreeGrouping.Class ? document.Elements.Concat(document.ElementTypes).Count() : document.Elements.Count();
        using (Assert.Multiple())
        {
            await Assert.That(rows.Select(static row => row.RowId)).HasDistinctItems();
            await Assert.That(rows.Where(static row => row.ChildCount == 0).Select(static row => row.ObjectId).Distinct().Count()).IsGreaterThan(elementCount);
        }
    }

    [Test]
    public async Task GetChildren_Portion_ContainsRequestedRows(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var groups = await connection.GetGroupsAsync(cancellationToken);
        var branch = groups.Single(static row => row.Name == "Materials");
        var materials = await connection.GetChildrenAsync(branch, cancellationToken);

        // Act
        var portion = await connection.Client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = branch.RowId, Skip = 100, Take = 100 }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(portion.Rows.Select(row => row.RowId)).IsEquivalentTo(materials.Skip(100).Select(row => row.RowId));
            await Assert.That(portion.Skip).IsEqualTo(100);
            await Assert.That(portion.TotalCount).IsEqualTo(131);
        }
    }

    [Test]
    public async Task GetChildren_Type_ReplacesRepeatedNameWithId(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var types = await connection.GetChildrenAsync("Doors", cancellationToken);

        // Act
        var doors = await connection.Client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = types[0].RowId, Skip = 0, Take = 1 }, cancellationToken);
        var door = connection.Addin.Revit.Session.ActiveDocument!.FindElement(long.Parse(doors.Rows[0].Name))!;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(door.Name).IsEqualTo(types[0].Name);
            await Assert.That(doors.Rows[0].Description).IsEqualTo(door.Mark);
        }
    }

    [Test]
    public async Task GetChildren_Revit_ShowsNumberOfChildren(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var rows = await connection.GetChildrenAsync("Autodesk Revit 2027", cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rows.Take(4).Select(static row => row.Name)).IsEquivalentTo(["Application", "UIApplication", "UIControlledApplication", "UI components"], CollectionOrdering.Matching);
            await Assert.That(rows[3].Description).IsEqualTo("10 tabs");
        }
    }

    [Test]
    public async Task GetChildren_UnknownRow_IsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = "r:Category/d:1/Roofs", Skip = 0, Take = 10 }, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = "r:Category/d:1/Roofs" });
    }

    [Test]
    [Arguments("675211", 1)]
    [Arguments("675211, 875211; 350211", 3)]
    [Arguments("875211.WallType", 1)]
    [Arguments("875211.Orientation", 1)]
    [Arguments("curtain panels", 1)]
    [Arguments("ArchitecturalWall", 1)]
    [Arguments("ComponentManager", 1)]
    [Arguments("no such element", 0)]
    [Arguments("", 0)]
    public async Task Find_Text_ReturnsMatchingRows(string text, int expectedCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var result = await connection.Client.Tree.FindAsync(new FindRowsRequest { Text = text, Skip = 0, Take = 2 }, cancellationToken);

        // Assert
        await Assert.That(result.TotalCount).IsEqualTo(expectedCount);
        await Assert.That(result.Rows.Count).IsEqualTo(Math.Min(expectedCount, 2));
    }

    [Test]
    public async Task Find_PartOfName_ReturnsElementsAndBranchOfTypes(CancellationToken cancellationToken)
    {
        // Arrange
        const string text = "partition";
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wallCount = connection.Addin.Revit.Session.ActiveDocument!.Walls.Count(static wall => wall.Name.Contains(text, StringComparison.OrdinalIgnoreCase));

        // Act
        var result = await connection.Client.Tree.FindAsync(new FindRowsRequest { Text = text, Skip = 0, Take = 2 }, cancellationToken);

        // Assert
        await Assert.That(result.TotalCount).IsEqualTo(wallCount + 1);
        await Assert.That(result.Rows).Count().IsEqualTo(2);
    }

    [Test]
    public async Task Find_IfcGuidOfType_ReturnsType(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wallType = connection.Addin.Revit.Session.ActiveDocument!.GetElementTypes("Walls")[0];

        // Act
        var result = await connection.Client.Tree.FindAsync(new FindRowsRequest { Text = wallType.IfcGuid, Skip = 0, Take = 1 }, cancellationToken);
        var types = await connection.Client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = result.Rows[0].RowId, Skip = 0, Take = 10 }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Rows[0].Name).IsEqualTo("Element types");
            await Assert.That(types.Rows.Single().Description).IsEqualTo($"{wallType.Id}");
        }
    }

    [Test]
    public async Task Find_TwoDocuments_ReturnsOneRowForEachWithMatches(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        connection.Addin.Revit.OpenDocument(ModelSize.Empty);

        // Act
        var levels = await connection.Client.Tree.FindAsync(new FindRowsRequest { Text = "Level 2", Skip = 0, Take = 10 }, cancellationToken);
        var projectRows = await connection.GetChildrenAsync(levels.Rows[1], cancellationToken);
        var walls = await connection.Client.Tree.FindAsync(new FindRowsRequest { Text = "Walls", Skip = 0, Take = 10 }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(levels.Rows.Select(static row => row.Name)).IsEquivalentTo(["Snowdon Towers Sample Architectural.rvt", "Project1"], CollectionOrdering.Matching);
            await Assert.That(projectRows.Select(static row => row.Name)).IsEquivalentTo(["Level 2", "Floor Plan: Level 2"]);
            await Assert.That(walls.Rows.Select(static row => row.Name)).Contains("Snowdon Towers Sample Architectural.rvt").And.DoesNotContain("Project1");
        }
    }

    [Test]
    public async Task GetObjects_Category_ReturnsElementsOfEachType(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var groups = await connection.GetGroupsAsync(cancellationToken);
        var walls = groups.Single(static row => row.Name == "Walls");
        var types = await connection.GetChildrenAsync(walls, cancellationToken);
        var firstWalls = await connection.GetChildrenAsync(types[0], cancellationToken);

        // Act
        var result = await connection.Client.Tree.GetObjectsAsync(new GetObjectsRequest { RowId = walls.RowId }, cancellationToken);
        var firstWall = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [result.ObjectIds[0], firstWalls[0].ObjectId!] }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.ObjectIds.Distinct()).Count().IsEqualTo(412);
            await Assert.That(result.Groups.Select(static group => group.RowId)).IsEquivalentTo(types.Select(static type => type.RowId), CollectionOrdering.Matching);
            await Assert.That(result.Groups.Sum(static group => group.ObjectCount)).IsEqualTo(412);
            await Assert.That(firstWall.Objects[0].Path).IsEqualTo(firstWall.Objects[1].Path);
        }
    }

    [Test]
    [Arguments("Schemas")]
    [Arguments("Updaters")]
    public async Task GetObjects_GroupOfRevit_ReturnsEachRow(string name, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var rows = await connection.GetChildrenAsync("Autodesk Revit 2027", cancellationToken);
        var branch = rows.Single(row => row.Name == name);

        // Act
        var result = await connection.Client.Tree.GetObjectsAsync(new GetObjectsRequest { RowId = branch.RowId }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.ObjectIds).Count().IsEqualTo(branch.ChildCount);
            await Assert.That(result.Groups).IsEmpty();
        }
    }

    [Test]
    public async Task GetObjects_RowWithObject_IsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var roots = await connection.Client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Tree.GetObjectsAsync(new GetObjectsRequest { RowId = roots.Rows[0].RowId }, cancellationToken));

        // Assert
        await Assert.That(error).IsTypeOf<NotFoundError>();
    }

    [Test]
    [Arguments(TreeGrouping.Category, "875211", "Walls")]
    [Arguments(TreeGrouping.Level, "875211", "Walls")]
    [Arguments(TreeGrouping.Class, "875211", "Wall")]
    [Arguments(TreeGrouping.Category, "875211.Geometry[0][0].Faces[0]", "Walls")]
    [Arguments(TreeGrouping.Category, "875211.Location.Curve.GetEndPoint()[0]", "Walls")]
    public async Task GetBranches_WallOrItsPart_ReturnsPlacesOfWall(TreeGrouping grouping, string path, string expectedGroup, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var openObject = await connection.OpenAsync(path, cancellationToken);

        // Act
        var rows = await ReadBranchAsync(connection, openObject.ObjectId, grouping, cancellationToken);
        var wall = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [rows[^1].ObjectId!] }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rows[0].Name).IsEqualTo("Snowdon Towers Sample Architectural.rvt");
            await Assert.That(rows[^3].Name).IsEqualTo(expectedGroup);
            await Assert.That(wall.Objects[0].Path).IsEqualTo("875211");
        }
    }

    [Test]
    [Arguments("Document", "Snowdon Towers Sample Architectural.rvt")]
    [Arguments("Document.ProjectInformation", "Snowdon Towers Sample Architectural.rvt", "Project Information", "1901")]
    [Arguments("Document.ActiveView", "Snowdon Towers Sample Architectural.rvt", "Floor Plan: Level 1")]
    [Arguments("Revit", "Autodesk Revit 2027")]
    [Arguments("UIApplication.ActiveUIDocument", "Autodesk Revit 2027", "UIApplication")]
    [Arguments("Ribbon[\"Architecture\"]", "Autodesk Revit 2027", "UI components", "Architecture")]
    public async Task GetBranches_OtherObject_ReturnsPlacesOfItsRows(string path, params string[] expectedNames)
    {
        // Arrange
        var cancellationToken = TestContext.Current!.Execution.CancellationToken;
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var openObject = await connection.OpenAsync(path, cancellationToken);

        // Act
        var rows = await ReadBranchAsync(connection, openObject.ObjectId, TreeGrouping.Category, cancellationToken);

        // Assert
        await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo(expectedNames, CollectionOrdering.Matching);
    }

    [Test]
    [Arguments(TreeGrouping.Category)]
    [Arguments(TreeGrouping.Level)]
    [Arguments(TreeGrouping.Class)]
    public async Task GetBranches_ElementType_ReturnsFirstGroupWithItsElements(TreeGrouping grouping, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var document = connection.Addin.Revit.Session.ActiveDocument!;
        var elementType = document.GetElementTypes("Walls")[0];
        var lowestLevel = document.Walls.Where(wall => wall.Name == elementType.Name).MinBy(static wall => wall.Level!.ElevationMeters)!.Level!;
        var wallType = await connection.OpenAsync($"{elementType.Id}", cancellationToken);
        string[] expectedNames = grouping switch
        {
            TreeGrouping.Level => [lowestLevel.Name, "Walls", elementType.Name],
            TreeGrouping.Class => ["WallType", elementType.Name],
            _ => ["Walls", elementType.Name]
        };

        // Act
        var rows = await ReadBranchAsync(connection, wallType.ObjectId, grouping, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rows.Skip(1).Select(static row => row.Name)).IsEquivalentTo(expectedNames, CollectionOrdering.Matching);
            await Assert.That(rows[^1].ObjectId is not null).IsEqualTo(grouping is TreeGrouping.Class).Because("only a row of the class opens the type");
        }
    }

    [Test]
    [Arguments("")]
    [Arguments(".875211")]
    [Arguments(".875211.Location")]
    [Arguments(".875211.WallType")]
    public async Task GetBranches_ObjectOfLinkedDocument_ReturnsLink(string path, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var link = connection.Addin.Revit.Session.ActiveDocument!.GetElements("RVT Links")[0];
        var openObject = await connection.OpenAsync($"{link.Id}.GetLinkDocument(){path}", cancellationToken);

        // Act
        var rows = await ReadBranchAsync(connection, openObject.ObjectId, TreeGrouping.Category, cancellationToken);
        var owner = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [rows[^1].ObjectId!] }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rows[0].Name).IsEqualTo("Snowdon Towers Sample Architectural.rvt");
            await Assert.That(rows[1].Name).IsEqualTo("RVT Links");
            await Assert.That(owner.Objects.Single().Element!.ElementId).IsEqualTo(link.Id);
        }
    }

    [Test]
    [Arguments("Views", "Floor Plan: Level 1")]
    [Arguments("Schedules", "Schedule: Room Finish Schedule")]
    [Arguments("Sheets", "Sheet: A100 - Level 1 Plan")]
    public async Task GetBranches_View_HasOneNameInEachResponse(string category, string expectedName, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var viewId = connection.Addin.Revit.Session.ActiveDocument!.GetElements(category)[0].Id;

        // Act
        var view = await connection.OpenAsync($"{viewId}", cancellationToken);
        var rows = await ReadBranchAsync(connection, view.ObjectId, TreeGrouping.Category, cancellationToken);
        var values = await connection.ReadAsync((await connection.OpenAsync("Document", cancellationToken)).ObjectId, cancellationToken, $"{viewId}");
        var foundViews = await connection.Client.Search.FindAsync(new FindElementsRequest { Category = category, Text = expectedName, Conditions = [], Skip = 0, Take = 1 }, cancellationToken);
        var foundRows = await connection.Client.Tree.FindAsync(new FindRowsRequest { Text = expectedName, Skip = 0, Take = 10 }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(view.Name).IsEqualTo(expectedName);
            await Assert.That(rows[^1].Name).IsEqualTo(expectedName);
            await Assert.That(values[0].Value!.Text).IsEqualTo($"{expectedName}, ID{viewId}");
            await Assert.That(foundViews.Objects.Select(static foundView => foundView.Name)).Contains(expectedName);
            await Assert.That(foundRows.Rows.Select(static row => row.Name)).Contains(expectedName);
        }
    }

    [Test]
    public async Task GetBranches_LevelOfSecondDocument_ReturnsPlacesInThisDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var levelId = connection.Addin.Revit.OpenDocument(ModelSize.Empty).GetElements("Levels")[1].Id;
        var level = await connection.Client.Inspection.OpenAsync(new OpenObjectRequest { Path = $"{levelId}", DocumentId = "d:2" }, cancellationToken);

        // Act
        var rows = await ReadBranchAsync(connection, level.ObjectId, TreeGrouping.Category, cancellationToken);

        // Assert
        await Assert.That(rows.Select(static row => row.Name).Take(2)).IsEquivalentTo(["Project1", "Levels"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetBranches_DeletedElementBetweenOthers_ReturnsBranchOfEachObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var levels = connection.Addin.Revit.Session.ActiveDocument!.GetElements("Levels").Take(3).ToArray();
        var objectIds = new List<string>();

        foreach (var level in levels)
        {
            objectIds.Add((await connection.OpenAsync($"{level.Id}", cancellationToken)).ObjectId);
        }

        // Act
        ModelCommands.Delete(connection.Addin.Revit, [levels[1]]);
        var result = await connection.Client.Tree.GetBranchesAsync(new GetBranchesRequest { ObjectIds = objectIds, Grouping = TreeGrouping.Category }, cancellationToken);

        // Assert
        await Assert.That(result.Branches.Select(static branch => branch.Rows.Count)).IsEquivalentTo([3, 0, 3], CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetBranches_ClosedDocument_IsEmpty(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var document = await connection.OpenAsync("Document", cancellationToken);
        connection.Addin.Revit.CloseDocument(connection.Addin.Revit.Session.ActiveDocument!);

        // Act
        var result = await connection.Client.Tree.GetBranchesAsync(new GetBranchesRequest { ObjectIds = [document.ObjectId], Grouping = TreeGrouping.Category }, cancellationToken);

        // Assert
        await Assert.That(result.Branches.Single().Rows).IsEmpty();
    }

    [Test]
    public async Task GetBranches_ReleasedObject_IsRejected(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Tree.GetBranchesAsync(new GetBranchesRequest { ObjectIds = ["o:unknown"], Grouping = TreeGrouping.Category }, cancellationToken));

        // Assert
        await Assert.That(error).IsTypeOf<NotFoundError>();
    }

    [Test]
    public async Task GetRoots_NoDocument_ContainsOnlyApplication(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        connection.Addin.Revit.CloseDocument(connection.Addin.Revit.Session.ActiveDocument!);

        // Act
        var roots = await connection.Client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, cancellationToken);
        var root = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [roots.Rows.Single().ObjectId!] }, cancellationToken);

        // Assert
        await Assert.That(root.Objects.Single().Path).IsEqualTo("Revit");
    }

    private static async Task<IReadOnlyList<TreeRow>> ReadBranchAsync(EmulatedConnection connection, string objectId, TreeGrouping grouping, CancellationToken cancellationToken)
    {
        var result = await connection.Client.Tree.GetBranchesAsync(new GetBranchesRequest { ObjectIds = [objectId], Grouping = grouping }, cancellationToken);
        var roots = await connection.Client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = grouping }, cancellationToken);
        var level = roots.Rows;
        var rows = new List<TreeRow>();

        foreach (var place in result.Branches.Single().Rows)
        {
            var row = level[place.Index];
            await Assert.That(row.RowId).IsEqualTo(place.RowId);
            rows.Add(row);
            level = row.ChildCount > 0 ? await connection.GetChildrenAsync(row, cancellationToken) : [];
        }

        return rows;
    }
}
