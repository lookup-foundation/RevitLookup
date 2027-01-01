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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Tree;

internal sealed class TreeRootsTests : IDisposable
{
    private readonly TreeClient _client = new();

    [After(Test)]
    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task GetRoots_OneDocument_ReturnsItBeforeRevit(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);

        // Act
        var roots = await _client.GetRootsAsync(TreeGrouping.Category, cancellationToken);
        var description = await _client.Connection.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [roots[0].ObjectId!] }, cancellationToken));

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(roots.Select(static row => row.Name)).IsEquivalentTo(["d:1.rvt", "Autodesk Revit 2027"], CollectionOrdering.Matching);
            await Assert.That(roots.Select(static row => (row.HasChildren, row.ChildCount))).IsEquivalentTo(new (bool, int?)[] { (true, null), (true, 9) }, CollectionOrdering.Matching).Because("the number of the groups requires a pass over the elements");
            await Assert.That(description.Objects[0].Path).IsEqualTo("Document");
            await Assert.That(_client.Elements.ReadElements).IsEmpty();
        }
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
            await Assert.That(roots.Select(static row => row.DocumentId)).IsEquivalentTo(["d:1", "d:2", null], CollectionOrdering.Matching);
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
}
