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

using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Search;
using RevitLookup.Backend.Tests.Inspection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Backend.Tests.Tree;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Search;
using RevitLookup.Contracts.Tree;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Search;

internal sealed class RevitSearchTests : IDisposable
{
    private readonly InspectionClient _client = new();
    private readonly FakeRevitElements _elements;
    private readonly RevitSearch<SampleDocument> _search;

    public RevitSearchTests()
    {
        _elements = new FakeRevitElements(_client.Model, _client.TimeProvider);
        _search = new RevitSearch<SampleDocument>(_client.Objects, _elements);
    }

    [Before(Test)]
    public void AddElements()
    {
        SampleBuilding.AddTo(_client.Document);
        _client.Document.Elements[201].Parameters.Add("Length", new ProjectValue("6000 mm") { Number = 6000.0000000001, Accuracy = 1 });
        _client.Document.Elements[202].Parameters.Add("Length", new ProjectValue("4500 mm") { Number = 4500, Accuracy = 1 });
        _client.Document.Elements[203].Parameters.Add("Comments", new ProjectValue("Load-bearing"));
    }

    [After(Test)]
    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task Find_NoCondition_ReturnsElementsWithoutTypes(CancellationToken cancellationToken)
    {
        // Act
        var result = await FindAsync(new FindElementsRequest { Conditions = [], Skip = 0, Take = 100 }, cancellationToken);

        // Assert
        await Assert.That(GetElementIds(result)).IsEquivalentTo([20L, 10L, 204L, 203L, 202L, 201L, 301L, 401L], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("brick", null, null, null, "203,202,201")]
    [Arguments(null, "walls", null, null, "204,203,202,201")]
    [Arguments(null, "Wall", null, null, "")]
    [Arguments(null, "OST_Walls", null, null, "204,203,202,201")]
    [Arguments(null, "OST_Roofs", null, null, "")]
    [Arguments(null, null, "SampleWall", null, "204,203,202,201")]
    [Arguments(null, null, "RevitLookup.Backend.Tests.Inspection.Model.SampleLevel", null, "20,10")]
    [Arguments(null, null, "Wall", null, "")]
    [Arguments(null, null, null, "ground floor", "202,201,301")]
    [Arguments(null, null, null, "Basement", "")]
    [Arguments("Exterior", "Walls", "SampleElement", "Roof", "203")]
    public async Task Find_Properties_ReturnsElementsWithAllOfThem(string? text, string? category, string? className, string? level, string expectedElements, CancellationToken cancellationToken)
    {
        // Act
        var result = await FindAsync(new FindElementsRequest { Text = text, Category = category, Class = className, Level = level, Conditions = [], Skip = 0, Take = 100 }, cancellationToken);

        // Assert
        await Assert.That(string.Join(",", GetElementIds(result))).IsEqualTo(expectedElements);
    }

    [Test]
    public async Task Find_View_ReturnsTitleWithType(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Document.Add(new SampleView { Id = 501, Name = "Level 1", Category = "Views" });

        // Act
        var result = await FindAsync(new FindElementsRequest { Text = "floor plan", Conditions = [], Skip = 0, Take = 100 }, cancellationToken);

        // Assert
        await Assert.That(result.Objects.Select(static view => view.Name)).IsEquivalentTo(["Floor Plan: Level 1"]);
    }

    [Test]
    [Arguments("Length > 5000", "201")]
    [Arguments("Length = 6000", "201")]
    [Arguments("Length <= 4500", "202")]
    [Arguments("Comments = load-bearing", "203")]
    [Arguments("Length = long", "")]
    [Arguments("Height > 0", "")]
    public async Task Find_Condition_ComparesValueInProjectUnits(string condition, string expectedElements, CancellationToken cancellationToken)
    {
        // Act
        var result = await FindAsync(new FindElementsRequest { Conditions = [condition], Skip = 0, Take = 100 }, cancellationToken);

        // Assert
        await Assert.That(string.Join(",", GetElementIds(result))).IsEqualTo(expectedElements);
    }

    [Test]
    [Arguments("Length", null, "202,201")]
    [Arguments("Length", "Length > 5000", "201")]
    [Arguments("Height", null, "")]
    public async Task Find_Parameter_ReturnsElementsThatHaveIt(string parameter, string? condition, string expectedElements, CancellationToken cancellationToken)
    {
        // Act
        var result = await FindAsync(new FindElementsRequest { Parameter = parameter, Conditions = condition is null ? [] : [condition], Skip = 0, Take = 100 }, cancellationToken);

        // Assert
        await Assert.That(string.Join(",", GetElementIds(result))).IsEqualTo(expectedElements);
    }

    [Test]
    public async Task Find_BuiltInCategory_EqualsGroupOfTree(CancellationToken cancellationToken)
    {
        // Arrange
        using var treeClient = new TreeClient();
        var search = new RevitSearch<SampleDocument>(treeClient.Connection.Objects, treeClient.Elements);
        SampleBuilding.AddTo(treeClient.Document);
        treeClient.Document.Add(new SampleElement { Id = 205, Name = "Wall opening", Category = "Walls" });
        var walls = (await treeClient.GetGroupsAsync(TreeGrouping.Category, cancellationToken)).Single(static row => row.Name == "Walls");

        // Act
        var result = await treeClient.Connection.CompleteAsync(search.FindAsync(new FindElementsRequest { Category = "OST_Walls", Conditions = [], Skip = 0, Take = 100 }, cancellationToken));

        // Assert
        await Assert.That(GetElementIds(result)).IsEquivalentTo(await ReadElementIdsAsync(walls));

        return;

        async Task<IEnumerable<long>> ReadElementIdsAsync(TreeRow row)
        {
            if (row.ChildCount == 0)
            {
                var description = await treeClient.Connection.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [row.ObjectId!] }, cancellationToken));

                return [description.Objects[0].Element!.ElementId];
            }

            var children = await treeClient.GetChildrenAsync(row, cancellationToken);
            var elementIds = new List<long>();

            foreach (var child in children.Rows)
            {
                elementIds.AddRange(await ReadElementIdsAsync(child));
            }

            return elementIds;
        }
    }

    [Test]
    public async Task Find_CountOnly_OpensNoElement(CancellationToken cancellationToken)
    {
        // Act
        var result = await FindAsync(new FindElementsRequest { Category = "OST_Walls", Conditions = [], Skip = 0, Take = 0 }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.TotalCount).IsEqualTo(4);
            await Assert.That(result.Objects).IsEmpty();
            await Assert.That(_client.Objects.Registry.Count).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Find_SeveralConditions_ReturnsElementsThatMeetAll(CancellationToken cancellationToken)
    {
        // Act
        var result = await FindAsync(new FindElementsRequest { Conditions = ["Length > 4000", "Length < 5000"], Skip = 0, Take = 100 }, cancellationToken);

        // Assert
        await Assert.That(GetElementIds(result)).IsEquivalentTo([202L]);
    }

    [Test]
    public async Task Find_InvalidCondition_ThrowsNotFound(CancellationToken cancellationToken)
    {
        // Act
        var response = FindAsync(new FindElementsRequest { Conditions = ["Length"], Skip = 0, Take = 100 }, cancellationToken);

        // Assert
        var exception = await Assert.That(async () => await response).Throws<ContractException>();
        await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = "Length" });
    }

    [Test]
    public async Task Find_Part_OpensOnlyItsElements(CancellationToken cancellationToken)
    {
        // Act
        var result = await FindAsync(new FindElementsRequest { Category = "Walls", Conditions = [], Skip = 1, Take = 2 }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetElementIds(result)).IsEquivalentTo([203L, 202L], CollectionOrdering.Matching);
            await Assert.That((result.Skip, result.TotalCount)).IsEqualTo((1, 4));
            await Assert.That(_client.Objects.Registry.Count).IsEqualTo(2);
        }
    }

    [Test]
    [Arguments("d:2")]
    [Arguments(null)]
    public async Task Find_ClosedDocument_ThrowsDocumentClosed(string? documentId, CancellationToken cancellationToken)
    {
        // Arrange
        _client.Model.CloseDocument(_client.Document);

        // Act
        var response = FindAsync(new FindElementsRequest { DocumentId = documentId, Conditions = [], Skip = 0, Take = 100 }, cancellationToken);

        // Assert
        var exception = await Assert.That(async () => await response).Throws<ContractException>();
        await Assert.That(exception!.Error).IsTypeOf<DocumentClosedError>();
    }

    [Test]
    public async Task Find_SecondDocument_ReturnsItsElements(CancellationToken cancellationToken)
    {
        // Arrange
        var document = _client.Model.OpenDocument("d:2");
        document.Add(new SampleElement { Id = 1, Name = "Grid A", Category = "Grids" });

        // Act
        var result = await FindAsync(new FindElementsRequest { DocumentId = "d:2", Conditions = [], Skip = 0, Take = 100 }, cancellationToken);

        // Assert
        await Assert.That(GetElementIds(result)).IsEquivalentTo([1L]);
    }

    private Task<FindElementsResult> FindAsync(FindElementsRequest request, CancellationToken cancellationToken)
    {
        return _client.CompleteAsync(_search.FindAsync(request, cancellationToken));
    }

    private static List<long> GetElementIds(FindElementsResult result)
    {
        return [..result.Objects.Select(static foundObject => foundObject.Element!.ElementId)];
    }
}
