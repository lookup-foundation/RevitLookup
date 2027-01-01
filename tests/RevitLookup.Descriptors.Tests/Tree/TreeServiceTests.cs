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

using RevitLookup.Contracts.Tree;
using RevitLookup.Inspection.Objects;
using RevitLookup.Sessions;
using TUnit.Assertions.Enums;

namespace RevitLookup.Descriptors.Tests.Tree;

internal sealed class TreeServiceTests : ActiveDocumentTest
{
    [Test]
    [Arguments(TreeGrouping.Category)]
    [Arguments(TreeGrouping.Level)]
    [Arguments(TreeGrouping.Class)]
    public async Task GetChildren_Wall_IsInBranchOfItsType(TreeGrouping grouping, CancellationToken cancellationToken)
    {
        // Arrange
        string[] branchNames = grouping switch
        {
            TreeGrouping.Level => [((Level)Document.GetElement(Wall.LevelId)).Name, Wall.Category.Name, Wall.WallType.Name],
            TreeGrouping.Class => [nameof(Autodesk.Revit.DB.Wall), Wall.WallType.Name],
            _ => [Wall.Category.Name, Wall.WallType.Name]
        };

        // Act
        var roots = await Task.Run(() => Tree.GetRootsAsync(new GetRootsRequest { Grouping = grouping }, cancellationToken), cancellationToken);
        var documentRow = roots.Rows.Single(row => row.Name == RevitSession.GetName(Document));
        var documentRows = await GetChildrenAsync(documentRow, cancellationToken);
        var rows = documentRows;

        foreach (var branchName in branchNames)
        {
            rows = await GetChildrenAsync(rows.Last(row => row.Name == branchName), cancellationToken);
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(documentRows[0].Name).IsEqualTo(Document.ActiveView.Title);
            await Assert.That(documentRows[0].Description).IsEqualTo("Active view");
            await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo([$"{Wall.Id.ToInt64()}"]);
        }
    }

    [Test]
    [Arguments(TreeGrouping.Category)]
    [Arguments(TreeGrouping.Level)]
    [Arguments(TreeGrouping.Class)]
    public async Task GetBranches_Wall_ReturnsPlacesOfItsRows(TreeGrouping grouping, CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await OpenAsync($"{Wall.Id.ToInt64()}", cancellationToken);
        var roots = await Task.Run(() => Tree.GetRootsAsync(new GetRootsRequest { Grouping = grouping }, cancellationToken), cancellationToken);

        // Act
        var result = await Task.Run(() => Tree.GetBranchesAsync(new GetBranchesRequest { ObjectIds = [wall.ObjectId], Grouping = grouping }, cancellationToken), cancellationToken);

        // Assert
        var rows = roots.Rows;
        var branch = result.Branches.Single();

        using (Assert.Multiple())
        {
            foreach (var place in branch.Rows)
            {
                await Assert.That(rows[place.Index].RowId).IsEqualTo(place.RowId);
                rows = place == branch.Rows[^1] ? [rows[place.Index]] : await GetChildrenAsync(rows[place.Index], cancellationToken);
            }

            await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo([$"{Wall.Id.ToInt64()}"]);
        }
    }

    [Test]
    public async Task GetObjects_Category_ReturnsWall(CancellationToken cancellationToken)
    {
        // Arrange
        var roots = await Task.Run(() => Tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, cancellationToken), cancellationToken);
        var documentRows = await GetChildrenAsync(roots.Rows.Single(row => row.Name == RevitSession.GetName(Document)), cancellationToken);
        var walls = documentRows.Last(row => row.Name == Wall.Category.Name);

        // Act
        var result = await Task.Run(() => Tree.GetObjectsAsync(new GetObjectsRequest { RowId = walls.RowId }, cancellationToken), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.ObjectIds).HasSingleItem();
            await Assert.That(result.Groups.Select(static group => (group.Name, group.ObjectCount))).IsEquivalentTo([(Wall.WallType.Name, 1)]);
        }
    }

    [Test]
    [Arguments(TreeGrouping.Category)]
    [Arguments(TreeGrouping.Level)]
    public async Task GetBranches_WallType_ReturnsGroupWithItsWall(TreeGrouping grouping, CancellationToken cancellationToken)
    {
        // Arrange
        var wall = await OpenAsync($"{Wall.Id.ToInt64()}", cancellationToken);
        var wallType = await OpenAsync($"{Wall.WallType.Id.ToInt64()}", cancellationToken);

        // Act
        var result = await Task.Run(() => Tree.GetBranchesAsync(new GetBranchesRequest { ObjectIds = [wall.ObjectId, wallType.ObjectId], Grouping = grouping }, cancellationToken), cancellationToken);

        // Assert
        await Assert.That(result.Branches[1].Rows).IsEquivalentTo(result.Branches[0].Rows.SkipLast(1), CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetBranches_ActiveView_ReturnsFirstRowOfDocument(CancellationToken cancellationToken)
    {
        // Arrange
        var view = await OpenAsync($"{Document.ActiveView.Id.ToInt64()}", cancellationToken);

        // Act
        var result = await Task.Run(() => Tree.GetBranchesAsync(new GetBranchesRequest { ObjectIds = [view.ObjectId], Grouping = TreeGrouping.Category }, cancellationToken), cancellationToken);

        // Assert
        await Assert.That(result.Branches.Single().Rows.Skip(1).Select(static row => row.Index)).IsEquivalentTo([0]);
    }

    [Test]
    public async Task Find_Identifiers_ReturnsWall(CancellationToken cancellationToken)
    {
        // Arrange
        var wallId = $"{Wall.Id.ToInt64()}";
        var ifcGuid = Wall.get_Parameter(BuiltInParameter.IFC_GUID).AsString();

        using (Assert.Multiple())
        {
            foreach (var text in (string[])[wallId, Wall.UniqueId, ifcGuid])
            {
                // Act
                var result = await FindAsync(text, cancellationToken);

                // Assert
                await Assert.That(result.Rows.Select(static row => row.Description)).Contains(wallId).Because(text);
            }
        }
    }

    [Test]
    public async Task Find_IfcGuidOfType_ReturnsType(CancellationToken cancellationToken)
    {
        // Arrange
        var ifcGuid = Wall.WallType.get_Parameter(BuiltInParameter.IFC_TYPE_GUID).AsString();

        // Act
        var result = await FindAsync(ifcGuid, cancellationToken);

        // Assert
        await Assert.That(result.Rows.Select(static row => row.Name)).IsEquivalentTo(["Element types"]);
    }

    [Test]
    public async Task Find_RenamedType_ReturnsWallWithNewName(CancellationToken cancellationToken)
    {
        // Arrange
        const string typeName = "Partition of the test";
        var missingResult = await FindAsync(typeName, cancellationToken);

        using (var transaction = new Transaction(Document, "Rename the type"))
        {
            transaction.Start();
            Wall.WallType.Name = typeName;
            transaction.Commit();
        }

        // Act
        var result = await FindAsync(typeName, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(missingResult.TotalCount).IsEqualTo(0);
            await Assert.That(result.Rows.Select(static row => row.Description)).Contains($"{Wall.Id.ToInt64()}");
        }
    }

    [Test]
    public async Task GetChildren_Revit_ContainsObjectsOfApi(CancellationToken cancellationToken)
    {
        // Arrange
        var roots = await Task.Run(() => Tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, cancellationToken), cancellationToken);

        // Act
        var rows = await GetChildrenAsync(roots.Rows[^1], cancellationToken);

        // Assert
        await Assert.That(string.Join(", ", rows.Select(static row => row.Name))).IsEqualTo("Application, UIApplication, UIControlledApplication, UI components, Commands, Performance adviser, Updaters, Schemas, External services");
    }

    [Test]
    [Arguments("Commands[\"ArchitecturalWall\"]", "Autodesk.Revit.UI.RevitCommandId")]
    [Arguments("Ribbon", "Autodesk.Windows.ComponentManager")]
    [Arguments("Rules[0]", "Autodesk.Revit.DB.PerformanceAdviserRuleId")]
    public async Task Open_PathOfRevit_ReturnsObject(string path, string expectedType, CancellationToken cancellationToken)
    {
        // Act
        var description = await OpenAsync(path, cancellationToken);

        // Assert
        await Assert.That(description.Type).IsEqualTo(expectedType);
    }

    private async Task<IReadOnlyList<TreeRow>> GetChildrenAsync(TreeRow row, CancellationToken cancellationToken)
    {
        var children = await Task.Run(() => Tree.GetChildrenAsync(new GetChildrenRequest { RowId = row.RowId, Skip = 0, Take = 100 }, cancellationToken), cancellationToken);

        return children.Rows;
    }

    private Task<TreeRows> FindAsync(string text, CancellationToken cancellationToken)
    {
        return Task.Run(() => Tree.FindAsync(new FindRowsRequest { Text = text, Skip = 0, Take = 100 }, cancellationToken), cancellationToken);
    }
}
