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

using RevitLookup.Contracts.Search;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Playground.Tests.Revit.Tree;

internal sealed class EmulatedTreeTests
{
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
