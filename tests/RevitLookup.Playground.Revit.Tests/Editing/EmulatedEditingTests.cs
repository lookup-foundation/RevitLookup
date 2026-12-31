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

using System.Globalization;
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Search;
using RevitLookup.Playground.Revit.Editing;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Revit.Tests.Editing;

internal sealed class EmulatedEditingTests
{
    private const string Wall = "875211";
    private const string Door = "350211";

    [Test]
    public async Task Write_SeveralObjects_ReturnsNewValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var door = await connection.OpenAsync(Door, cancellationToken);

        // Act
        var result = await connection.Client.Editing.WriteAsync(new WriteMembersRequest
        {
            Changes =
            [
                new MemberChange { ObjectId = wall.ObjectId, MemberPath = "Parameters[\"Unconnected Height\"]", Value = "2700" },
                new MemberChange { ObjectId = wall.ObjectId, MemberPath = "Parameters[\"Location Line\"]", Value = "Core Centerline" },
                new MemberChange { ObjectId = door.ObjectId, MemberPath = "Pinned", Value = "true" }
            ],
            MaxItemCount = 3,
            MaxTextLength = 1000
        }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Objects.Select(static members => members.ObjectId)).IsEquivalentTo([wall.ObjectId, door.ObjectId]);
            await Assert.That(result.Objects[0].Members[0].Value).IsEqualTo(new QuantityValue { Value = 2700, Unit = "mm", InternalValue = 2700 / 304.8, Text = "2700 mm" });
            await Assert.That(result.Objects[0].Members[1].Value!.Text).IsEqualTo("Core Centerline");
            await Assert.That(result.Objects[1].Members[0].Value!.Text).IsEqualTo("true");
            await Assert.That(result.Warnings).IsEmpty();
        }
    }

    [Test]
    public async Task Write_DuplicateMark_ReturnsWarning(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var door = await connection.OpenAsync(Door, cancellationToken);

        // Act
        var result = await connection.Client.Editing.WriteAsync(new WriteMembersRequest { Changes = [new MemberChange { ObjectId = door.ObjectId, MemberPath = "Parameters[\"Mark\"]", Value = "2" }], MaxItemCount = 3, MaxTextLength = 1000 }, cancellationToken);
        var mark = await connection.ReadAsync(door.ObjectId, cancellationToken, "Parameters[\"Mark\"]");

        // Assert
        await Assert.That(result.Warnings).IsEquivalentTo(["Elements have duplicate \"Mark\" values."]);
        await Assert.That(mark[0].Value!.Text).IsEqualTo("2");
    }

    [Test]
    [Arguments("Parameters[\"Length\"]", "100", "\"Length\" is read-only.")]
    [Arguments("Parameters[\"Base Offset\"]", "low", "The text is not a number with a unit.")]
    [Arguments("Parameters[\"Structural\"]", "Maybe", "\"Maybe\" is not a valid value of \"Structural\".")]
    [Arguments("CrossSection", "Round", "\"Round\" is not a valid value of \"CrossSection\".")]
    public async Task Write_InvalidChange_ChangesNothing(string path, string value, string expectedMessage, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var request = new WriteMembersRequest { Changes = [new MemberChange { ObjectId = wall.ObjectId, MemberPath = "Parameters[\"Comments\"]", Value = "Demolish" }, new MemberChange { ObjectId = wall.ObjectId, MemberPath = path, Value = value }], MaxItemCount = 3, MaxTextLength = 1000 };

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Editing.WriteAsync(request, cancellationToken));
        var comments = await connection.ReadAsync(wall.ObjectId, cancellationToken, "Parameters[\"Comments\"]");

        // Assert
        await Assert.That(((RevitRejectedError)error).Messages).IsEquivalentTo([expectedMessage]);
        await Assert.That(comments[0].Value).IsTypeOf<NullValue>();
    }

    [Test]
    public async Task ShouldRejectTransactions_ChangeAndDeletion_ChangeNothing(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        connection.Addin.Revit.Session.ShouldRejectTransactions = true;

        // Act
        var writeError = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Editing.WriteAsync(new WriteMembersRequest { Changes = [new MemberChange { ObjectId = wall.ObjectId, MemberPath = "Parameters[\"Mark\"]", Value = "W-1" }], MaxItemCount = 3, MaxTextLength = 1000 }, cancellationToken));
        var deletionError = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Editing.DeleteAsync(new DeleteElementsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken));
        var mark = await connection.ReadAsync(wall.ObjectId, cancellationToken, "Parameters[\"Mark\"]");

        // Assert
        await Assert.That(writeError).IsTypeOf<RevitRejectedError>();
        await Assert.That(deletionError).IsTypeOf<RevitRejectedError>();
        await Assert.That(mark[0].Value?.Text).IsEqualTo(connection.Addin.Revit.Session.ActiveDocument!.Walls[0].OriginalMark);
    }

    [Test]
    public async Task Delete_Wall_CountsDependentElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var dependentElements = await connection.ReadAsync(wall.ObjectId, cancellationToken, "GetDependentElements");

        // Act
        var result = await connection.Client.Editing.DeleteAsync(new DeleteElementsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken);
        var walls = await connection.Client.Search.FindAsync(new FindElementsRequest { Category = "Walls", Conditions = [], Skip = 0, Take = 0 }, cancellationToken);

        // Assert
        await Assert.That(result.DeletedCount).IsEqualTo(((CollectionValue)dependentElements[0].Value!).ItemCount);
        await Assert.That(walls.TotalCount).IsEqualTo(411);
    }

    [Test]
    public async Task Undo_DeletedWalls_ReturnsEachDeletionToItsPlace(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var revit = connection.Addin.Revit;
        var document = revit.Session.ActiveDocument!;
        var elements = document.Elements.ToArray();
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        await connection.Client.Editing.DeleteAsync(new DeleteElementsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken);
        ModelCommands.Delete(revit, [document.GetElements("Walls")[0]]);
        var transactions = new List<ModelTransaction>();
        revit.TransactionCommitted += (_, transaction) => transactions.Add(transaction);

        // Act
        revit.Undo();
        var isRestoredAfterFirstUndo = document.FindElement(long.Parse(Wall, CultureInfo.InvariantCulture)) is not null;
        revit.Undo();
        var description = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [wall.ObjectId] }, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isRestoredAfterFirstUndo).IsFalse().Because("the first undo returns the wall of the last deletion");
            await Assert.That(document.Elements).IsEquivalentTo(elements, CollectionOrdering.Matching);
            await Assert.That(description.Objects.Single().Name).IsEqualTo(wall.Name);
            await Assert.That(transactions.Select(static transaction => transaction.IsUndone)).IsEquivalentTo([true, true]);
            await Assert.That(transactions[1].Name).IsEqualTo($"Delete {wall.Name}");
            await Assert.That(revit.CanUndo).IsFalse();
        }
    }

    [Test]
    public async Task CanUndo_ClosedDocument_IsFalse(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var revit = connection.Addin.Revit;
        ModelCommands.Delete(revit, [revit.Session.ActiveDocument!.GetElements("Walls")[0]]);
        var canUndoBeforeClosing = revit.CanUndo;

        // Act
        revit.CloseDocument(revit.Session.ActiveDocument!);

        // Assert
        await Assert.That(canUndoBeforeClosing).IsTrue();
        await Assert.That(revit.CanUndo).IsFalse();
    }

    [Test]
    public async Task Delete_ActiveView_IsRejected(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var view = await connection.OpenAsync("Document.ActiveView", cancellationToken);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Editing.DeleteAsync(new DeleteElementsRequest { ObjectIds = [view.ObjectId] }, cancellationToken));

        // Assert
        await Assert.That(view.Actions.Single(static action => action.Id == "delete").CanExecute).IsFalse();
        await Assert.That(((RevitRejectedError)error).Messages).IsEquivalentTo(["ElementId cannot be deleted."]);
    }

    [Test]
    public async Task Write_LongText_ReturnsStartAndFullLength(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var change = new MemberChange { ObjectId = wall.ObjectId, MemberPath = "Parameters[\"Comments\"]", Value = new string('a', 2000) };

        // Act
        var result = await connection.Client.Editing.WriteAsync(new WriteMembersRequest { Changes = [change], MaxItemCount = 3, MaxTextLength = 80 }, cancellationToken);

        // Assert
        await Assert.That(result.Objects[0].Members[0].Value).IsEqualTo(new TextValue { Text = new string('a', 80), Length = 2000 });
    }

    [Test]
    [Arguments("3000", 3000)]
    [Arguments("3000 mm", 3000)]
    [Arguments("10'", 3048)]
    public async Task Write_LengthWithUnit_ConvertsToUnitOfProject(string text, double expectedMillimeters, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);

        // Act
        var result = await WriteAsync(connection, wall.ObjectId, "Parameters[\"Unconnected Height\"]", text, cancellationToken);

        // Assert
        await Assert.That(((QuantityValue)result.Objects[0].Members[0].Value!).Value).IsEqualTo(expectedMillimeters).Within(0.001);
    }

    [Test]
    public async Task Write_ObjectsOfTwoDocuments_ChangesNothing(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var wall = await connection.OpenAsync(Wall, cancellationToken);
        var element = connection.Addin.Revit.OpenDocument(ModelSize.Empty).Elements.First();
        var otherElement = await connection.Client.Inspection.OpenAsync(new OpenObjectRequest { Path = $"{element.Id}", DocumentId = element.Document.Id }, cancellationToken);
        var request = new WriteMembersRequest { Changes = [new MemberChange { ObjectId = wall.ObjectId, MemberPath = "Pinned", Value = "true" }, new MemberChange { ObjectId = otherElement.ObjectId, MemberPath = "Pinned", Value = "true" }], MaxItemCount = 3, MaxTextLength = 1000 };

        // Act
        var writeError = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Editing.WriteAsync(request, cancellationToken));
        var deletionError = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Editing.DeleteAsync(new DeleteElementsRequest { ObjectIds = [wall.ObjectId, otherElement.ObjectId] }, cancellationToken));

        // Assert
        await Assert.That(((RevitRejectedError)writeError).Messages).IsEquivalentTo(["The objects belong to different documents. Change the objects of one document at a time."]);
        await Assert.That(((RevitRejectedError)deletionError).Messages).IsEquivalentTo(((RevitRejectedError)writeError).Messages);
        await Assert.That(connection.Addin.Revit.CanUndo).IsFalse();
    }

    [Test]
    public async Task Undo_ChangedDoors_RestoresPreviousValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var doors = connection.Addin.Revit.Session.ActiveDocument!.GetElements("Doors").Take(10).ToArray();
        var objects = new List<string>();
        foreach (var door in doors)
        {
            objects.Add((await connection.OpenAsync($"{door.Id}", cancellationToken)).ObjectId);
        }

        // Act
        await connection.Client.Editing.WriteAsync(new WriteMembersRequest { Changes = [..objects.Select(static objectId => new MemberChange { ObjectId = objectId, MemberPath = "Parameters[\"Mark\"]", Value = "D" })], MaxItemCount = 3, MaxTextLength = 1000 }, cancellationToken);
        var changedMarks = doors.Select(static door => door.Mark).Distinct().ToArray();
        connection.Addin.Revit.Undo();

        // Assert
        await Assert.That(changedMarks.Single()).IsEqualTo("D");
        await Assert.That(doors.Select(static door => door.Mark)).IsEquivalentTo(doors.Select(static door => door.OriginalMark), CollectionOrdering.Matching);
    }

    private static Task<WriteMembersResult> WriteAsync(EmulatedConnection connection, string objectId, string path, string value, CancellationToken cancellationToken)
    {
        return connection.Client.Editing.WriteAsync(new WriteMembersRequest { Changes = [new MemberChange { ObjectId = objectId, MemberPath = path, Value = value }], MaxItemCount = 3, MaxTextLength = 1000 }, cancellationToken);
    }
}
