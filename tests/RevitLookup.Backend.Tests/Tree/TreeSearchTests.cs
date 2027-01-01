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

using System.Runtime.CompilerServices;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Tree;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Tree;

internal sealed class TreeSearchTests : IDisposable
{
    private const string UniqueIdOfWall = "60f91daf-3dd7-4283-a86d-24137b73f3da-000000cb";

    private readonly TreeClient _client = new();

    [Before(Test)]
    public void AddElements()
    {
        SampleBuilding.AddTo(_client.Document);
    }

    [After(Test)]
    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    [Arguments("201 202 301", "201,202,301")]
    [Arguments("201, 202; 301", "201,202,301")]
    [Arguments("201\r\n202\r\n301\r\n", "201,202,301")]
    [Arguments("Door 1", "301")]
    [Arguments("door 1, Project information", "301,401")]
    [Arguments("201, Door 1", "201,301")]
    [Arguments("201 Door 1", "")]
    [Arguments("2O2Fr$t4X7Zf8NOew3FNr2", "202")]
    [Arguments("2o2fr$t4x7zf8noew3fnr2", "")]
    [Arguments(UniqueIdOfWall, "203")]
    [Arguments($"{UniqueIdOfWall}\t2O2Fr$t4X7Zf8NOew3FNr2\t301", "202,203,301")]
    [Arguments("999", "")]
    public async Task Find_NamesAndIdentifiers_ReturnsElements(string text, string expectedElements, CancellationToken cancellationToken)
    {
        // Act
        var result = await _client.FindAsync(text, cancellationToken);

        // Assert
        await Assert.That(string.Join(",", result.Rows.Select(static row => row.Description))).IsEqualTo(expectedElements);
    }

    [Test]
    public async Task Find_NameOfType_ReturnsOnlyElementsWithNameAndType(CancellationToken cancellationToken)
    {
        // Act
        var result = await _client.FindAsync(SampleBuilding.BrickTypeName, cancellationToken);
        var types = await _client.GetChildrenAsync(result.Rows[^1], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Rows.GetTexts()).IsEquivalentTo([$"{SampleBuilding.BrickTypeName} | 201", $"{SampleBuilding.BrickTypeName} | 202", $"{SampleBuilding.BrickTypeName} | 203", "Element types | 1"], CollectionOrdering.Matching);
            await Assert.That(types.Rows.GetTexts()).IsEquivalentTo([$"{SampleBuilding.BrickTypeName} | 101"]);
        }
    }

    [Test]
    public async Task Find_IfcGuidOfType_ReturnsType(CancellationToken cancellationToken)
    {
        // Act
        var result = await _client.FindAsync("3vB2YO$MX4xv5uCqZZG05x", cancellationToken);
        var types = await _client.GetChildrenAsync(result.Rows[0], cancellationToken);

        // Assert
        await Assert.That(types.Rows.GetTexts()).IsEquivalentTo([$"{SampleBuilding.BrickTypeName} | 101"]);
    }

    [Test]
    public async Task Find_NameOfCategory_ReturnsBranchWithItsElements(CancellationToken cancellationToken)
    {
        // Act
        var result = await _client.FindAsync("levels", cancellationToken);
        var levels = await _client.GetChildrenAsync(result.Rows[0], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Rows.Select(static row => row.Name)).IsEquivalentTo(["Levels"]);
            await Assert.That(levels.Rows.Select(static row => row.Name)).IsEquivalentTo(["Ground floor", "Roof"], CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments("ArchitecturalWall", "Architectural Wall")]
    [Arguments("Architectural Wall", "Architectural Wall")]
    [Arguments("ComponentManager", "UI components")]
    [Arguments("commands", "Commands")]
    [Arguments("shadows, unused", "Views with shadows,Unused materials")]
    public async Task Find_ObjectOfRevit_ReturnsItInRevitRow(string text, string expectedNames, CancellationToken cancellationToken)
    {
        // Act
        var result = await _client.FindAsync(text, cancellationToken);
        var objects = await _client.GetChildrenAsync(result.Rows[0], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Rows.Select(static row => row.Name)).IsEquivalentTo(["Autodesk Revit 2027"]);
            await Assert.That(string.Join(",", objects.Rows.Select(static row => row.Name))).IsEqualTo(expectedNames);
            await Assert.That(result.Rows[0].ChildCount).IsEqualTo(objects.TotalCount);
        }
    }

    [Test]
    public async Task Find_FoundBranchOfRevit_ListsItsChildren(CancellationToken cancellationToken)
    {
        // Arrange
        var result = await _client.FindAsync("commands", cancellationToken);
        var objects = await _client.GetChildrenAsync(result.Rows[0], cancellationToken);

        // Act
        var commands = await _client.GetChildrenAsync(objects.Rows[0], cancellationToken);

        // Assert
        await Assert.That(commands.Rows.Select(static row => row.Name)).IsEquivalentTo(["Architectural Wall", "Door"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("201.Document", "SampleDocument")]
    [Arguments("Ribbon[\"Structure\"]", "Structure")]
    public async Task Find_Path_ReturnsItsValue(string path, string expectedText, CancellationToken cancellationToken)
    {
        // Act
        var result = await _client.FindAsync(path, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.TotalCount).IsEqualTo(1);
            await Assert.That(result.Rows[0].Name).Contains(expectedText);
            await Assert.That(result.Rows[0].ObjectId).IsNotNull();
            await Assert.That(result.Rows[0].HasChildren).IsFalse();
        }
    }

    [Test]
    [Arguments("")]
    [Arguments(" ")]
    [Arguments(",;")]
    [Arguments("201.Missing")]
    [Arguments("[[")]
    public async Task Find_TextWithoutMatch_ReturnsNoRows(string text, CancellationToken cancellationToken)
    {
        // Act
        var result = await _client.FindAsync(text, cancellationToken);

        // Assert
        await Assert.That(result.TotalCount).IsEqualTo(0);
    }

    [Test]
    public async Task Find_NextPart_ReadsNoElementAgain(CancellationToken cancellationToken)
    {
        // Arrange
        var firstPart = await _client.FindAsync("Brick", cancellationToken, skip: 0, take: 2);
        _client.Elements.ReadElements.Clear();

        // Act
        var secondPart = await _client.FindAsync("Brick", cancellationToken, skip: 2, take: 2);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(firstPart.Rows.Concat(secondPart.Rows).GetTexts()).IsEquivalentTo([$"{SampleBuilding.BrickTypeName} | 201", $"{SampleBuilding.BrickTypeName} | 202", $"{SampleBuilding.BrickTypeName} | 203", "Element types | 1"], CollectionOrdering.Matching);
            await Assert.That(secondPart.TotalCount).IsEqualTo(4);
            await Assert.That(_client.Elements.ReadElements).IsEmpty();
        }
    }

    [Test]
    public async Task Find_RenamedElement_ReturnsCurrentName(CancellationToken cancellationToken)
    {
        // Arrange
        await _client.FindAsync("Entrance", cancellationToken);
        _client.Document.Elements[301].Name = "Entrance";

        // Act
        _client.Elements.Change(_client.Document, 301);
        var result = await _client.FindAsync("Entrance", cancellationToken);

        // Assert
        await Assert.That(result.Rows.GetTexts()).IsEquivalentTo(["Entrance | 301"]);
    }

    [Test]
    public async Task Find_ElementAddedDuringPreviousSearch_ReturnsElement(CancellationToken cancellationToken)
    {
        // Arrange
        _client.Elements.ReadTime = TimeSpan.FromMilliseconds(30);
        var previousSearch = _client.Tree.FindAsync(new FindRowsRequest { Text = "Canopy", Skip = 0, Take = 100 }, cancellationToken);
        while (_client.Elements.ReadElements.Count < _client.Document.Elements.Count)
        {
            _client.Connection.RevitThread.RunIdle();
        }

        _client.Document.Add(new SampleElement { Id = 999, Name = "Canopy" });
        _client.Elements.Change(_client.Document, 999);
        await _client.Connection.CompleteAsync(previousSearch);

        // Act
        var result = await _client.FindAsync("Canopy", cancellationToken);

        // Assert
        await Assert.That(result.Rows.GetTexts()).IsEquivalentTo(["Canopy | 999"]);
    }

    [Test]
    public async Task Find_SeveralDocuments_ReturnsDocumentsWithMatches(CancellationToken cancellationToken)
    {
        // Arrange
        var secondDocument = _client.Connection.Model.OpenDocument("d:2");
        secondDocument.Add(new SampleElement { Id = 1, Name = "Grids", Category = "Grids" });
        secondDocument.Add(new SampleWallType { Id = 2, Name = "Grids" });

        // Act
        var result = await _client.FindAsync("Grids", cancellationToken);
        var matches = await _client.GetChildrenAsync(result.Rows[0], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Rows.GetTexts()).IsEquivalentTo(["d:2.rvt"]);
            await Assert.That(result.Rows[0].DocumentId).IsEqualTo("d:2");
            await Assert.That((result.Rows[0].HasChildren, result.Rows[0].ChildCount)).IsEqualTo((true, 3));
            await Assert.That(matches.Rows.GetTexts()).IsEquivalentTo(["Grids | 1", "Grids | 1", "Element types | 1"]);
        }
    }

    [Test]
    public async Task GetChildren_RowOfPreviousSearch_RepeatsItsSearch(CancellationToken cancellationToken)
    {
        // Arrange
        var result = await _client.FindAsync("Curtain", cancellationToken);
        await _client.FindAsync("Door", cancellationToken);

        // Act
        var types = await _client.GetChildrenAsync(result.Rows[^1], cancellationToken);

        // Assert
        await Assert.That(types.Rows.Select(static row => row.Name)).IsEquivalentTo(["Curtain Wall"]);
    }

    [Test]
    public async Task CloseDocument_FoundElements_ReleasesDocument(CancellationToken cancellationToken)
    {
        // Arrange
        var reference = OpenSecondDocument();
        await _client.FindAsync("Grid A", cancellationToken);

        // Act
        CloseSecondDocument();

        // Assert
        // The thread of the finished request can still return from its methods, and their stack references the document
        await Assert.That(() => IsReferenced(reference)).WaitsFor(static isReferenced => isReferenced.IsFalse(), TimeSpan.FromSeconds(30));
    }

    private static bool IsReferenced(WeakReference reference)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        return reference.IsAlive;
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WeakReference OpenSecondDocument()
    {
        var document = _client.Connection.Model.OpenDocument("d:2");
        document.Add(new SampleElement { Id = 1, Name = "Grid A" });

        return new WeakReference(document);
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private void CloseSecondDocument()
    {
        _client.Connection.Model.CloseDocument(_client.Connection.Model.FindDocument("d:2")!);
    }
}
