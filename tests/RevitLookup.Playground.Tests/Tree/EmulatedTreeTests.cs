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
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Playground.Tests.Tree;

internal sealed class EmulatedTreeTests
{
    [Test]
    public async Task GetRoots_Categories_StartWithActiveView(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var roots = await connection.Client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(roots.Rows[0].Name).IsEqualTo("Level 1");
            await Assert.That(roots.Rows.Single(static row => row.Name == "Walls").ChildCount).IsEqualTo(412);
            await Assert.That(roots.Rows[^2].Name).IsEqualTo("Element types");
            await Assert.That(roots.Rows[^1].Name).IsEqualTo("Autodesk Revit 2027");
            await Assert.That(roots.TotalCount).IsEqualTo(roots.Rows.Count);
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
        var document = connection.Addin.Revit.Session.Document!;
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
        var elementCount = document.Elements.Concat(document.ElementTypes).Count();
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
        var walls = await connection.GetChildrenAsync("Walls", cancellationToken);

        // Act
        var portion = await connection.Client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = "r:Category/Walls", Skip = 400, Take = 100 }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(portion.Rows).IsEquivalentTo(walls.Skip(400));
            await Assert.That(portion.Skip).IsEqualTo(400);
            await Assert.That(portion.TotalCount).IsEqualTo(412);
        }
    }

    [Test]
    public async Task GetChildren_UnknownRow_IsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Tree.GetChildrenAsync(new GetChildrenRequest { RowId = "r:Category/Roofs", Skip = 0, Take = 10 }, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = "r:Category/Roofs" });
    }

    [Test]
    [Arguments("partition", 203)]
    [Arguments("675211", 1)]
    [Arguments("675211, 875211; 350211", 3)]
    [Arguments("875211.WallType", 1)]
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
    public async Task GetRoots_NoDocument_ContainsOnlyApplication(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        connection.Addin.Revit.IsDocumentOpen = false;

        // Act
        var roots = await connection.Client.Tree.GetRootsAsync(new GetRootsRequest { Grouping = TreeGrouping.Category }, cancellationToken);
        var root = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [roots.Rows.Single().ObjectId!] }, cancellationToken);

        // Assert
        await Assert.That(root.Objects.Single().Path).IsEqualTo("Revit");
    }
}
