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
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Sessions;

namespace RevitLookup.Playground.Tests.Events;

internal sealed class EmulatedEventsTests
{
    private const string DocumentChanged = "Autodesk.Revit.ApplicationServices.Application.DocumentChanged";
    private const string DocumentClosed = "Autodesk.Revit.ApplicationServices.Application.DocumentClosed";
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
            await Assert.That(result.Names.Contains(SelectionChanged)).IsEqualTo(hasSelectionChanged);
        }
    }

    [Test]
    public async Task Raised_TransactionOfAddin_NamesItsMethod(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var events = await SubscribeAsync(connection, [DocumentChanged], cancellationToken);
        var doors = connection.Addin.Revit.Session.Document!.GetElements("Doors").Take(24).ToArray();

        // Act
        connection.Addin.Revit.Commit(() => new ModelTransaction { Name = "Renumber doors", ModifiedElements = doors, CalledFrom = "DoorTools.RenumberCommand.Execute" });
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
            await Assert.That(members[1].Value!.Text).IsEqualTo("Renumber doors");
        }
    }

    [Test]
    public async Task Raised_SelectionAndDocument_FollowRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var connection = await EmulatedConnection.OpenAsync(cancellationToken);
        var events = await SubscribeAsync(connection, [SelectionChanged, DocumentClosed], cancellationToken);

        // Act
        connection.Addin.Selection.Select([connection.Addin.Revit.Session.Document!.ActiveView]);
        connection.Addin.Revit.IsDocumentOpen = false;
        string[] names = [(await events.ReadAsync(cancellationToken)).Name, (await events.ReadAsync(cancellationToken)).Name, (await events.ReadAsync(cancellationToken)).Name];

        // Assert
        await Assert.That(names.Order()).IsEquivalentTo([DocumentClosed, SelectionChanged, SelectionChanged]);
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
