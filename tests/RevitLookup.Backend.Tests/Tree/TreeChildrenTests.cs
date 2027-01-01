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
using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Tree;

internal sealed class TreeChildrenTests : IDisposable
{
    private readonly TreeClient _client = new();

    [After(Test)]
    public void Dispose()
    {
        _client.Dispose();
    }

    [Test]
    public async Task GetChildren_Category_GroupsElementsByType(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        _client.Document.Add(new SampleElement { Id = 206, Name = "Wall sweep", Category = "Walls" });
        _client.Document.Add(new SampleElement { Id = 205, Name = "Wall opening", Category = "Walls" });
        _client.Document.Add(new SampleElement { Id = 207, Name = "Wall joint", Category = "Walls" });
        var walls = await GetWallsAsync(cancellationToken);

        // Act
        var children = await _client.GetChildrenAsync(walls, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(children.Rows.GetTexts()).IsEquivalentTo(["Curtain Wall | 1", $"{SampleBuilding.BrickTypeName} | 3", "Wall joint | 207", "Wall opening | 205", "Wall sweep | 206"], CollectionOrdering.Matching).Because("the elements without a type follow the types");
            await Assert.That(children.TotalCount).IsEqualTo(walls.ChildCount);
        }
    }

    [Test]
    public async Task GetChildren_Type_ReplacesRepeatedNameWithId(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        _client.Document.Elements[202].Name = string.Empty;
        _client.Document.Elements[203].Name = "Parapet";
        var brickWalls = await GetBrickWallsAsync(cancellationToken);

        // Act
        var children = await _client.GetChildrenAsync(brickWalls, cancellationToken);

        // Assert
        await Assert.That(children.Rows.GetTexts()).IsEquivalentTo(["201 | W-1", "202", "Parapet | 203"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task GetChildren_Part_ReturnsRequestedRowsAndTotal(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        var brickWalls = await GetBrickWallsAsync(cancellationToken);

        // Act
        var middle = await _client.GetChildrenAsync(brickWalls, cancellationToken, skip: 1, take: 1);
        var end = await _client.GetChildrenAsync(brickWalls, cancellationToken, skip: 2, take: int.MaxValue);
        var beyond = await _client.GetChildrenAsync(brickWalls, cancellationToken, skip: 3, take: 10);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(middle.Rows.Select(static row => row.Name)).IsEquivalentTo(["202"]);
            await Assert.That((middle.Skip, middle.TotalCount)).IsEqualTo((1, 3));
            await Assert.That(end.Rows.Select(static row => row.Name)).IsEquivalentTo(["203"]);
            await Assert.That(beyond.Rows).IsEmpty();
            await Assert.That(beyond.TotalCount).IsEqualTo(3);
        }
    }

    [Test]
    public async Task GetChildren_Element_OpensItsObject(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        var brickWalls = await GetBrickWallsAsync(cancellationToken);

        // Act
        var children = await _client.GetChildrenAsync(brickWalls, cancellationToken);
        var description = await _client.Connection.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [children.Rows[0].ObjectId!] }, cancellationToken));

        // Assert
        await Assert.That(description.Objects[0].Element).IsEqualTo(new ElementReference { DocumentId = "d:1", ElementId = 201 });
    }

    [Test]
    public async Task GetChildren_RenamedType_ReadsNamesOfItsElements(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        await _client.FindAsync("Brick", cancellationToken);

        foreach (var elementId in (long[])[101, 201, 202, 203])
        {
            _client.Document.Elements[elementId].Name = "Exterior - Stone";
        }

        // Act
        _client.Elements.Change(_client.Document, 101);
        var walls = await GetWallsAsync(cancellationToken);
        var types = await _client.GetChildrenAsync(walls, cancellationToken);
        var children = await _client.GetChildrenAsync(types.Rows[1], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(types.Rows[1].Name).IsEqualTo("Exterior - Stone");
            await Assert.That(children.Rows.Select(static row => row.Name)).IsEquivalentTo(["201", "202", "203"], CollectionOrdering.Matching).Because("the names of the walls repeat the new name of their type");
        }
    }

    [Test]
    public async Task GetChildren_ElementDeletedByCurrentCommand_IsMissing(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        var brickWalls = await GetBrickWallsAsync(cancellationToken);
        _client.Document.Elements.Remove(202);

        // Act
        var children = await _client.GetChildrenAsync(brickWalls, cancellationToken);

        // Assert
        await Assert.That(children.Rows.Select(static row => row.Name)).IsEquivalentTo(["201", "203"], CollectionOrdering.Matching);
    }

    [Test]
    [Arguments("group/d%3A1/Category/Ceilings")]
    [Arguments("group/d%3A1/Color")]
    [Arguments("search/0")]
    [Arguments("revit/Macros")]
    [Arguments("group/d%3A1/Category/Doors#301")]
    [Arguments("")]
    public async Task GetChildren_UnknownRow_ThrowsNotFound(string rowId, CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);

        // Act
        var response = _client.GetChildrenAsync(new TreeRow { RowId = rowId, Name = "Unknown", HasChildren = false }, cancellationToken);

        // Assert
        var exception = await Assert.That(async () => await response).Throws<ContractException>();
        await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = rowId });
    }

    [Test]
    public async Task GetChildren_ClosedDocument_ThrowsDocumentClosed(CancellationToken cancellationToken)
    {
        // Arrange
        SampleBuilding.AddTo(_client.Document);
        var walls = await GetWallsAsync(cancellationToken);
        _client.Connection.Model.CloseDocument(_client.Document);

        // Act
        var response = _client.GetChildrenAsync(walls, cancellationToken);

        // Assert
        var exception = await Assert.That(async () => await response).Throws<ContractException>();
        await Assert.That(exception!.Error).IsTypeOf<DocumentClosedError>();
    }

    [Test]
    public async Task GetChildren_Revit_DescribesObjectsAndGroups(CancellationToken cancellationToken)
    {
        // Arrange
        var roots = await _client.GetRootsAsync(TreeGrouping.Category, cancellationToken);

        // Act
        var objects = await _client.GetChildrenAsync(roots[^1], cancellationToken);
        var tabs = await _client.GetChildrenAsync(objects.Rows.Single(static row => row.Name == "UI components"), cancellationToken);
        var panels = await _client.GetChildrenAsync(tabs.Rows[0], cancellationToken);
        var commands = await _client.GetChildrenAsync(objects.Rows.Single(static row => row.Name == "Commands"), cancellationToken);
        var rules = await _client.GetChildrenAsync(objects.Rows.Single(static row => row.Name == "Performance adviser"), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(objects.Rows.GetTexts()).Contains("Application | SampleApplication").And.Contains("UI components | 2 tabs").And.Contains("Commands | 2").And.Contains("Performance adviser | 2 rules");
            await Assert.That(objects.Rows.Where(static row => row.ObjectId is null).Select(static row => row.Name)).IsEquivalentTo(["Commands", "Updaters", "Schemas", "External services"]).Because("a group opens no object");
            await Assert.That(objects.Rows.Where(static row => row.HasChildren).Select(static row => row.Name)).IsEquivalentTo(["UI components", "Commands", "Schemas", "External services", "Performance adviser"]).Because("only a row with children expands");
            await Assert.That(tabs.Rows.GetTexts()).IsEquivalentTo(["Architecture | 1 panel", "Structure | 1 panel"], CollectionOrdering.Matching);
            await Assert.That(panels.Rows.GetTexts()).IsEquivalentTo(["Build | 2 buttons"]);
            await Assert.That(commands.Rows.GetTexts()).IsEquivalentTo(["Architectural Wall", "Door"]).Because("all commands have the same class");
            await Assert.That(rules.Rows.GetTexts()).IsEquivalentTo(["Views with shadows", "Unused materials | Off"], CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Dispose_Tree_ReleasesIt()
    {
        // Act
        var reference = CreateAndDispose();

        GC.Collect();
        GC.WaitForPendingFinalizers();
        GC.Collect();

        // Assert
        await Assert.That(reference.IsAlive).IsFalse().Because("the events of the documents outlive a connection");
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private WeakReference CreateAndDispose()
    {
        using var connection = _client.Connection.Connect();

        return new WeakReference(connection.ServiceProvider.GetRequiredService<ITree>());
    }

    private async Task<TreeRow> GetWallsAsync(CancellationToken cancellationToken)
    {
        var groups = await _client.GetGroupsAsync(TreeGrouping.Category, cancellationToken);

        return groups.Single(static row => row.Name == "Walls");
    }

    private async Task<TreeRow> GetBrickWallsAsync(CancellationToken cancellationToken)
    {
        var walls = await GetWallsAsync(cancellationToken);
        var types = await _client.GetChildrenAsync(walls, cancellationToken);

        return types.Rows.Single(static row => row.Name == SampleBuilding.BrickTypeName);
    }
}
