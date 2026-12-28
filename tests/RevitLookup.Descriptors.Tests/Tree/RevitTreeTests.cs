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

namespace RevitLookup.Descriptors.Tests.Tree;

internal sealed class RevitTreeTests : ContractsTest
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
        var rows = roots.Rows;

        foreach (var branchName in branchNames)
        {
            var branch = rows.Last(row => row.Name == branchName);
            var children = await Task.Run(() => Tree.GetChildrenAsync(new GetChildrenRequest { RowId = branch.RowId, Skip = 0, Take = 100 }, cancellationToken), cancellationToken);
            rows = children.Rows;
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(roots.Rows[0].Name).IsEqualTo(Document.ActiveView.Name);
            await Assert.That(roots.Rows[0].Description).IsEqualTo("Active view");
            await Assert.That(rows.Select(static row => row.Name)).IsEquivalentTo([$"{Wall.Id.ToInt64()}"]);
        }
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
        var children = await Task.Run(() => Tree.GetChildrenAsync(new GetChildrenRequest { RowId = roots.Rows[^1].RowId, Skip = 0, Take = 100 }, cancellationToken), cancellationToken);

        // Assert
        await Assert.That(string.Join(", ", children.Rows.Select(static row => row.Name))).IsEqualTo("Application, UIApplication, UIControlledApplication, UI components, Commands, Performance adviser, Updaters, Schemas, External services");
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

    private Task<TreeRows> FindAsync(string text, CancellationToken cancellationToken)
    {
        return Task.Run(() => Tree.FindAsync(new FindRowsRequest { Text = text, Skip = 0, Take = 100 }, cancellationToken), cancellationToken);
    }
}
