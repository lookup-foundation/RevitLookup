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

using System.Threading.Channels;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Revit.Editing;
using RevitLookup.Playground.Revit.Events;
using RevitLookup.Playground.Revit.Model.Session;
using TUnit.Assertions.Enums;

namespace RevitLookup.Playground.Revit.Tests.Events;

internal sealed class EmulatedEventsTests
{
    private const string DocumentChanged = "Autodesk.Revit.ApplicationServices.Application.DocumentChanged";
    private const string DocumentClosed = "Autodesk.Revit.ApplicationServices.Application.DocumentClosed";
    private const string DocumentSaved = "Autodesk.Revit.ApplicationServices.Application.DocumentSaved";
    private const string DocumentSaving = "Autodesk.Revit.ApplicationServices.Application.DocumentSaving";
    private const string FileExported = "Autodesk.Revit.ApplicationServices.Application.FileExported";
    private const string Idling = "Autodesk.Revit.UI.UIApplication.Idling";
    private const string SelectionChanged = "Autodesk.Revit.UI.UIApplication.SelectionChanged";

    [Test]
    [Arguments(2022, false)]
    [Arguments(2023, true)]
    public async Task GetNames_RevitVersion_ContainsOnlyItsEvents(int revitVersion, bool hasSelectionChanged, CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, revitVersion);

        // Act
        var result = await connection.Client.Events.GetNamesAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Names).Contains(DocumentChanged);
            await Assert.That(result.Names).HasDistinctItems();
            await Assert.That(result.Names).DoesNotContain("Autodesk.Revit.ApplicationServices.Application.PositionsSaved").Because("the event is internal");
            await Assert.That(result.Names.Contains(SelectionChanged)).IsEqualTo(hasSelectionChanged);
        }
    }

    [Test]
    public async Task Raised_TransactionOfAddin_NamesItsMethod(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var events = await SubscribeAsync(connection, [DocumentChanged], cancellationToken);
        var doors = connection.Addin.Revit.Session.ActiveDocument!.GetElements("Doors").Take(24).ToArray();

        // Act
        connection.Addin.Revit.Session.Commit(new ModelTransaction { Document = connection.Addin.Revit.Session.ActiveDocument!, Name = "Renumber doors", ModifiedElements = doors, CalledFrom = "DoorTools.RenumberCommand.Execute" });
        var recordedEvent = await events.ReadAsync(cancellationToken);
        var arguments = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [recordedEvent.ObjectId] }, cancellationToken);
        var members = await connection.ReadAsync(recordedEvent.ObjectId, cancellationToken, "GetModifiedElementIds", "GetTransactionNames");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recordedEvent.Name).IsEqualTo(DocumentChanged);
            await Assert.That(recordedEvent.RaisedAt).IsEqualTo(connection.TimeProvider.GetUtcNow());
            await Assert.That(recordedEvent.CalledFrom).IsEqualTo("DoorTools.RenumberCommand.Execute");
            await Assert.That(arguments.Objects.Single().Description).IsEqualTo("Renumber doors: 24 modified");
            await Assert.That(((CollectionValue)members[0].Value!).ItemCount).IsEqualTo(24);
            await Assert.That(((CollectionValue)members[1].Value!).FirstItems).IsEquivalentTo(["Renumber doors"]);
        }
    }

    [Test]
    public async Task Raised_UndoneDeletion_ContainsReturnedElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var revit = connection.Addin.Revit;
        var document = revit.Session.ActiveDocument!;
        var wall = document.GetElements("Walls")[0];
        var elementCount = document.Elements.Count();
        ModelCommands.Delete(revit, [wall]);
        var deletedCount = elementCount - document.Elements.Count();
        var events = await SubscribeAsync(connection, [DocumentChanged], cancellationToken);

        // Act
        revit.Undo();
        var recordedEvent = await events.ReadAsync(cancellationToken);
        var arguments = await connection.Client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [recordedEvent.ObjectId] }, cancellationToken);
        var members = await connection.ReadAsync(recordedEvent.ObjectId, cancellationToken, "GetAddedElementIds", "GetDeletedElementIds", "Operation");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(arguments.Objects.Single().Description).IsEqualTo($"Delete {wall.Name}: {deletedCount} added");
            await Assert.That(((CollectionValue)members[0].Value!).ItemCount).IsEqualTo(deletedCount);
            await Assert.That(((CollectionValue)members[1].Value!).ItemCount).IsEqualTo(0);
            await Assert.That(members[2].Value!.Text).IsEqualTo("TransactionUndone");
        }
    }

    [Test]
    public async Task Raised_SelectionAndDocument_FollowRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var events = await SubscribeAsync(connection, [SelectionChanged, DocumentClosed], cancellationToken);

        // Act
        connection.Addin.Selection.Select([connection.Addin.Revit.Session.ActiveDocument!.ActiveView]);
        connection.Addin.Revit.CloseDocument(connection.Addin.Revit.Session.ActiveDocument!);
        string[] names = [(await events.ReadAsync(cancellationToken)).Name, (await events.ReadAsync(cancellationToken)).Name, (await events.ReadAsync(cancellationToken)).Name];

        // Assert
        await Assert.That(names.Order()).IsEquivalentTo([DocumentClosed, SelectionChanged, SelectionChanged]);
    }

    [Test]
    public async Task Raised_IdleRevit_RepeatsEventWithoutValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var events = await SubscribeAsync(connection, [Idling], cancellationToken);

        // Act
        connection.Addin.Events.Raise(new EmulatedEvent(Idling));
        connection.Addin.Events.Raise(new EmulatedEvent(Idling));
        var recordedEvents = new[] { await events.ReadAsync(cancellationToken), await events.ReadAsync(cancellationToken) };
        var members = await connection.Client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = recordedEvents[0].ObjectId, Filter = new MemberFilter() }, cancellationToken);
        var baseType = members.Members[0].DeclaringType;

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recordedEvents.Select(static recordedEvent => recordedEvent.ObjectId)).HasDistinctItems();
            await Assert.That(members.Members.Where(member => member.State is MemberState.Pending).Select(static member => member.DeclaringType).Distinct()).IsEquivalentTo([baseType]);
        }
    }

    [Test]
    public async Task Raised_CanceledSave_ReportsState(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var events = await SubscribeAsync(connection, [DocumentSaving, DocumentSaved], cancellationToken);

        // Act
        connection.Addin.Events.SaveDocument(isCanceled: true);
        var saving = await connection.ReadAsync((await events.ReadAsync(cancellationToken)).ObjectId, cancellationToken, "IsCancelled");
        var saved = await connection.ReadAsync((await events.ReadAsync(cancellationToken)).ObjectId, cancellationToken, "Status");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(saving[0].Value).IsEqualTo(new BooleanValue { Value = true, Text = "true" });
            await Assert.That(saved[0].Value!.Text).IsEqualTo("Cancelled");
        }
    }

    [Test]
    public async Task Raised_CompletedAction_IsNotCanceled(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var events = await SubscribeAsync(connection, [DocumentChanged, DocumentSaving, DocumentSaved, Idling], cancellationToken);

        // Act
        ModelCommands.RenumberDoors(connection.Addin.Revit);
        connection.Addin.Events.SaveDocument(isCanceled: false);
        connection.Addin.Events.Raise(new EmulatedEvent(Idling));
        var recordedEvents = await events.ReadAllAsync(cancellationToken).Take(4).ToArrayAsync(cancellationToken);
        var states = new Dictionary<string, string>();
        foreach (var recordedEvent in recordedEvents)
        {
            var members = await connection.ReadAsync(recordedEvent.ObjectId, cancellationToken, "Cancellable", "IsCancelled");
            states[recordedEvent.Name] = string.Join(", ", members.Select(static member => member.Value!.Text));
        }

        // Assert
        await Assert.That(states).IsEquivalentTo(new Dictionary<string, string>
        {
            [DocumentChanged] = "false, false",
            [DocumentSaving] = "true, false",
            [DocumentSaved] = "false, false",
            [Idling] = "false, false"
        });
    }

    [Test]
    public async Task Raised_SelectionChanged_HasReferenceToEachElement(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var events = await SubscribeAsync(connection, [SelectionChanged], cancellationToken);

        // Act
        connection.Addin.Selection.Select(connection.Addin.Revit.Session.ActiveDocument!.GetElements("Doors").Take(3));
        connection.Addin.Selection.Select([]);
        var selected = await connection.ReadAsync((await events.ReadAsync(cancellationToken)).ObjectId, cancellationToken, "GetReferences");
        var cleared = await connection.ReadAsync((await events.ReadAsync(cancellationToken)).ObjectId, cancellationToken, "GetReferences");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(((CollectionValue)selected[0].Value!).ItemCount).IsEqualTo(3);
            await Assert.That(((CollectionValue)cleared[0].Value!).ItemCount).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Raised_FailedExport_ReportsState(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var events = await SubscribeAsync(connection, [FileExported], cancellationToken);

        // Act
        connection.Addin.Events.ExportView(hasFailed: true);
        var members = await connection.ReadAsync((await events.ReadAsync(cancellationToken)).ObjectId, cancellationToken, "Status", "Format");

        // Assert
        await Assert.That(members.Select(static member => member.Value!.Text)).IsEquivalentTo(["Failed", "DWG"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Raised_SeveralSaves_PreservesArgumentsOfEachOne(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var events = await SubscribeAsync(connection, [DocumentSaved], cancellationToken);

        // Act
        connection.Addin.Events.SaveDocument(isCanceled: true);
        connection.Addin.Events.SaveDocument(isCanceled: false);
        var canceled = await connection.ReadAsync((await events.ReadAsync(cancellationToken)).ObjectId, cancellationToken, "Status");
        var saved = await connection.ReadAsync((await events.ReadAsync(cancellationToken)).ObjectId, cancellationToken, "Status");

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(canceled[0].Value!.Text).IsEqualTo("Cancelled");
            await Assert.That(saved[0].Value!.Text).IsEqualTo("Succeeded");
        }
    }

    [Test]
    public async Task Raised_DocumentClosedAfterEvent_RejectsItsArguments(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var events = await SubscribeAsync(connection, [DocumentSaved], cancellationToken);
        connection.Addin.Events.SaveDocument(isCanceled: false);
        var recordedEvent = await events.ReadAsync(cancellationToken);

        // Act
        connection.Addin.Revit.CloseDocument(connection.Addin.Revit.Session.ActiveDocument!);
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.ReadAsync(recordedEvent.ObjectId, cancellationToken, "Status"));

        // Assert
        await Assert.That(error).IsEqualTo(new DocumentClosedError());
    }

    [Test]
    public async Task Subscribe_UnknownEvent_IsNotFound(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken, 2022);

        // Act
        var error = await ContractAssertions.AssertRejectedAsync(() => connection.Client.Events.SubscribeAsync(new SubscribeRequest { Names = [DocumentChanged, SelectionChanged] }, cancellationToken));

        // Assert
        await Assert.That(error).IsEqualTo(new NotFoundError { MissingPart = SelectionChanged });
    }

    private static async Task<ChannelReader<RecordedEvent>> SubscribeAsync(EmulatedConnection connection, IReadOnlyList<string> names, CancellationToken cancellationToken)
    {
        var events = Channel.CreateUnbounded<RecordedEvent>();
        connection.Client.Events.Raised += (_, recordedEvent) => events.Writer.TryWrite(recordedEvent);
        await connection.Client.Events.SubscribeAsync(new SubscribeRequest { Names = names }, cancellationToken);

        return events.Reader;
    }
}
