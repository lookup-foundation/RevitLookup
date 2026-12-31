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
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Nerdbank.Streams;
using RevitLookup.Backend.Events;
using RevitLookup.Backend.Tests.Inspection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Sessions;
using TUnit.Assertions.Enums;

namespace RevitLookup.Backend.Tests.Events;

internal sealed class RevitEventsTests : IDisposable
{
    private const string DocumentChanged = "RevitLookup.Backend.Tests.Events.SampleApplication.DocumentChanged";
    private const string Idling = "RevitLookup.Backend.Tests.Events.SampleApplication.Idling";
    private const string Saving = "RevitLookup.Backend.Tests.Inspection.Model.SampleDocument.Saving";

    private readonly InspectionClient _client = new();
    private readonly RevitEvents<SampleDocument> _events;
    private readonly Channel<RecordedEvent> _recordedEvents = Channel.CreateUnbounded<RecordedEvent>();
    private readonly FakeEventSenders _senders;

    public RevitEventsTests()
    {
        _senders = new FakeEventSenders(_client.Model);
        _events = ActivatorUtilities.CreateInstance<RevitEvents<SampleDocument>>(_client.Services, _senders, new AddinCallFinder(typeof(RecordedEvent).Assembly), NullLogger<RevitEvents<SampleDocument>>.Instance);
        _events.Raised += (_, recordedEvent) => _recordedEvents.Writer.TryWrite(recordedEvent);
    }

    [After(Test)]
    public void Dispose()
    {
        _events.Dispose();
        _client.Dispose();
    }

    [Test]
    public async Task GetNames_ClassesWithEvents_ReadsMetadata(CancellationToken cancellationToken)
    {
        // Act
        var result = await _events.GetNamesAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(result.Names).IsEquivalentTo([DocumentChanged, Idling, Saving]);
            await Assert.That(_client.RevitThread.HasPostedAction).IsFalse();
        }
    }

    [Test]
    public async Task Subscribe_UnknownEvent_ThrowsNotFound(CancellationToken cancellationToken)
    {
        // Act
        var exception = await Assert.That(async () => await _events.SubscribeAsync(new SubscribeRequest { Names = [Idling, "Unknown"] }, cancellationToken)).Throws<ContractException>();

        // Assert
        await Assert.That(exception!.Error).IsEqualTo(new NotFoundError { MissingPart = "Unknown" });
    }

    [Test]
    public async Task Raised_SelectedEvent_OpensItsArguments(CancellationToken cancellationToken)
    {
        // Arrange
        await SubscribeAsync([DocumentChanged], cancellationToken);
        _client.TimeProvider.Advance(TimeSpan.FromMinutes(5));

        // Act
        _senders.Application.Idle();
        var eventArgs = _senders.Application.Commit(_client.Document);
        var readCount = eventArgs.ReadCount;
        var recordedEvent = await _recordedEvents.Reader.ReadAsync(cancellationToken);
        var members = await _client.ReadAsync(recordedEvent.ObjectId, [nameof(SampleEventArgs.Document)], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recordedEvent.Name).IsEqualTo(DocumentChanged);
            await Assert.That(recordedEvent.RaisedAt).IsEqualTo(_client.TimeProvider.GetUtcNow());
            await Assert.That(recordedEvent.CalledFrom).IsNull();
            await Assert.That(readCount).IsEqualTo(0).Because("the handler reads no member of the arguments");
            await Assert.That(members.Single().Value).IsNotNull();
        }
    }

#if NET
    [Test]
    public async Task Raised_TransactionOfAddin_RecordsCommittingMethod(CancellationToken cancellationToken)
    {
        // Arrange
        await SubscribeAsync([DocumentChanged], cancellationToken);

        // Act
        SampleAddin.Run("Execute", () => _senders.Application.Commit(_client.Document));

        // Assert
        var recordedEvent = await _recordedEvents.Reader.ReadAsync(cancellationToken);
        await Assert.That(recordedEvent.CalledFrom).IsEqualTo("DoorTools.RenumberCommand.Execute");
    }

#endif
    [Test]
    public async Task Raised_DocumentOpenedAfterStart_RecordsItsEvents(CancellationToken cancellationToken)
    {
        // Arrange
        await SubscribeAsync([Saving], cancellationToken);

        // Act
        var document = _senders.OpenDocument("d:2");
        document.Save();
        _client.Document.Save();
        var recordedEvents = new[] { await _recordedEvents.Reader.ReadAsync(cancellationToken), await _recordedEvents.Reader.ReadAsync(cancellationToken) };
        var documentIds = recordedEvents.Select(recordedEvent => _client.Objects.Registry.Resolve(recordedEvent.ObjectId).Document!.Id);

        // Assert
        await Assert.That(documentIds).IsEquivalentTo(["d:2", "d:1"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Read_EventOfAnotherDocument_ReceivesItsDocument(CancellationToken cancellationToken)
    {
        // Arrange
        var document = _senders.OpenDocument("d:2");
        await SubscribeAsync([DocumentChanged], cancellationToken);
        _senders.Application.Commit(document);
        var objectId = (await _recordedEvents.Reader.ReadAsync(cancellationToken)).ObjectId;

        // Act
        var source = _client.Objects.Registry.Resolve(objectId);
        _senders.CloseDocument(document);
        var exception = await Assert.That(() => _client.Objects.Registry.Resolve(objectId)).Throws<ContractException>();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(source.Document).IsSameReferenceAs(document);
            await Assert.That(exception!.Error).IsEqualTo(new DocumentClosedError());
        }
    }

    [Test]
    public async Task Read_InvalidatedArguments_ThrowsObjectDeleted(CancellationToken cancellationToken)
    {
        // Arrange
        await SubscribeAsync([DocumentChanged], cancellationToken);
        var eventArgs = _senders.Application.Commit(_client.Document);
        var recordedEvent = await _recordedEvents.Reader.ReadAsync(cancellationToken);

        // Act
        eventArgs.IsValid = false;
        var response = _client.SendAsync(inspection => inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [recordedEvent.ObjectId] }, cancellationToken));

        // Assert
        var exception = await Assert.That(async () => await response).Throws<ContractException>();

        using (Assert.Multiple())
        {
            await Assert.That((exception!.Error as ObjectDeletedError)?.ObjectIds).IsEquivalentTo([recordedEvent.ObjectId]);
            await Assert.That(eventArgs.ReadCount).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Subscribe_OtherNames_ReplacesHandlers(CancellationToken cancellationToken)
    {
        // Arrange
        await SubscribeAsync([DocumentChanged, Idling], cancellationToken);

        // Act
        await SubscribeAsync([Idling, Idling], cancellationToken);
        var handlerCount = _senders.Application.HandlerCount;
        await SubscribeAsync([], cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(handlerCount).IsEqualTo(1);
            await Assert.That(_senders.Application.HandlerCount).IsEqualTo(0);
            await Assert.That(_senders.HasChangedHandler).IsFalse();
        }
    }

    [Test]
    public async Task Subscribe_ClosedDocument_RemovesOnlyHandlersOfOpenSenders(CancellationToken cancellationToken)
    {
        // Arrange
        await SubscribeAsync([DocumentChanged, Saving], cancellationToken);

        // Act
        _senders.CloseDocument(_client.Document);
        await SubscribeAsync([], cancellationToken);

        // Assert
        await Assert.That(_senders.Application.HandlerCount).IsEqualTo(0);
    }

    [Test]
    public async Task Dispose_ClosedConnection_RemovesHandlers(CancellationToken cancellationToken)
    {
        // Arrange
        var (addinStream, clientStream) = FullDuplexStream.CreatePair();
        using var server = AddinServer.Open(addinStream, new AddinContracts { Session = new FakeSession(), Events = _events, Owner = _events }, NullLogger.Instance);
        using var client = AddinClient.Open(clientStream, NullLogger.Instance);
        var request = client.Events.SubscribeAsync(new SubscribeRequest { Names = [DocumentChanged, Idling] }, cancellationToken);
        await WaitForPostAsync(cancellationToken);
        _client.RevitThread.RunAll();
        await request;
        var handlerCount = _senders.Application.HandlerCount;

        // Act
        client.Dispose();
        await WaitForPostAsync(cancellationToken);
        _senders.Application.Idle();
        _client.RevitThread.RunAll();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(handlerCount).IsEqualTo(2);
            await Assert.That(_senders.Application.HandlerCount).IsEqualTo(0);
            await Assert.That(_client.Objects.Registry.Count).IsEqualTo(0).Because("the recording stops before Revit removes the handlers");
        }
    }

    [Test]
    public async Task Dispose_DialogInRevit_RemovesHandlersAfterIt(CancellationToken cancellationToken)
    {
        // Arrange
        await SubscribeAsync([DocumentChanged], cancellationToken);
        _client.RevitThread.WaitReason = WaitReason.DialogOpen;
        _client.RevitThread.IsRefusing = true;

        // Act
        _events.Dispose();
        _client.TimeProvider.Advance(TimeSpan.FromSeconds(30));
        var handlerCountDuringDialog = _senders.Application.HandlerCount;
        _client.RevitThread.IsRefusing = false;

        while (_senders.Application.HandlerCount > 0)
        {
            _client.TimeProvider.Advance(TimeSpan.FromSeconds(1));
            _client.RevitThread.RunAll();
            await Task.Delay(TimeSpan.FromMilliseconds(1), cancellationToken);
        }

        // Assert
        await Assert.That(handlerCountDuringDialog).IsEqualTo(1);
        await Assert.That(_senders.Application.HandlerCount).IsEqualTo(0);
    }

    [Test]
    public async Task SendersChanged_EndOfSession_RemovesHandlers(CancellationToken cancellationToken)
    {
        // Arrange
        await SubscribeAsync([DocumentChanged, Idling, Saving], cancellationToken);

        // Act
        _senders.Stop();
        _client.Document.Save();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_senders.Application.HandlerCount).IsEqualTo(0);
            await Assert.That(_client.Objects.Registry.Count).IsEqualTo(0);
        }
    }

    private async Task SubscribeAsync(IReadOnlyList<string> names, CancellationToken cancellationToken)
    {
        var request = _events.SubscribeAsync(new SubscribeRequest { Names = names }, cancellationToken);
        _client.RevitThread.RunAll();
        await request;
    }

    private async Task WaitForPostAsync(CancellationToken cancellationToken)
    {
        while (!_client.RevitThread.HasPostedAction)
        {
            await Task.Delay(TimeSpan.FromMilliseconds(1), cancellationToken);
        }
    }
}
