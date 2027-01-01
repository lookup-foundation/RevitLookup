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


using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Desktop.Sessions;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Sessions;

internal sealed class RevitSessionTests
{
    private const string FirstDocumentId = "d:1";
    private const string SecondDocumentId = "d:2";

    private readonly RevitSession _session = new(new ImmediateSynchronizationContext());

    [Test]
    public async Task IsClosed_DocumentDisappearsFromState_ReturnsTrue()
    {
        // Arrange
        Initialize(FirstDocumentId, SecondDocumentId);

        // Act
        Update(SecondDocumentId);

        // Assert
        await Assert.That(_session.IsClosed(FirstDocumentId)).IsTrue();
        await Assert.That(_session.IsClosed(SecondDocumentId)).IsFalse();
    }

    [Test]
    public async Task IsClosed_DocumentThatNoStateContained_ReturnsFalse()
    {
        // Arrange
        Initialize(FirstDocumentId);

        // Act
        Update();

        // Assert
        await Assert.That(_session.IsClosed(SecondDocumentId)).IsFalse().Because("the notification about the opened document can follow the request for its window");
    }

    [Test]
    public async Task IsClosed_StateBeforeHandshake_KnowsItsDocuments()
    {
        // Act
        Update(FirstDocumentId);
        Initialize();
        Update();

        // Assert
        await Assert.That(_session.IsClosed(FirstDocumentId)).IsTrue();
    }

    [Test]
    public async Task GetSelection_SelectionsOfTwoDocuments_ReturnsLastOneOfEach()
    {
        // Arrange
        Initialize(FirstDocumentId, SecondDocumentId);
        var changedDocumentIds = new List<string>();
        _session.SelectionChanged += (_, eventArgs) => changedDocumentIds.Add(eventArgs.DocumentId);

        // Act
        _session.UpdateSelection(new SelectionState { DocumentId = FirstDocumentId, ObjectIds = ["o:1"] });
        _session.UpdateSelection(new SelectionState { DocumentId = FirstDocumentId, ObjectIds = ["o:2"] });
        _session.UpdateSelection(new SelectionState { DocumentId = SecondDocumentId, ObjectIds = ["o:3"] });

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(_session.GetSelection(FirstDocumentId)).IsEquivalentTo(["o:2"]);
            await Assert.That(_session.GetSelection(SecondDocumentId)).IsEquivalentTo(["o:3"]);
            await Assert.That(changedDocumentIds).IsEquivalentTo([FirstDocumentId, FirstDocumentId, SecondDocumentId]);
        }
    }

    [Test]
    public async Task GetSelection_ClosedDocument_ReturnsEmptyList()
    {
        // Arrange
        Initialize(FirstDocumentId);
        _session.UpdateSelection(new SelectionState { DocumentId = FirstDocumentId, ObjectIds = ["o:1"] });

        // Act
        Update();

        // Assert
        await Assert.That(_session.GetSelection(FirstDocumentId)).IsEmpty();
    }

    [Test]
    [TestExecutor<SeparateThreadTestExecutor>]
    public async Task UpdateState_NotificationsFromOtherThread_RaisesEachEventInOrderWithItsState()
    {
        // Arrange
        var session = new RevitSession(SynchronizationContext.Current!);
        var threadId = Environment.CurrentManagedThreadId;
        var events = new List<string>();
        session.StateChanged += (_, _) => AddEvent($"{session.State.Documents.Count} documents");
        session.SelectionChanged += (_, eventArgs) => AddEvent($"selection {session.GetSelection(eventArgs.DocumentId)[0]}");
        session.ModelChanged += (_, _) => AddEvent("model");
        session.UnitsChanged += (_, _) => AddEvent("units");

        // Act
        await Task.Run(() =>
        {
            session.UpdateState(CreateState(FirstDocumentId));
            session.UpdateSelection(new SelectionState { DocumentId = FirstDocumentId, ObjectIds = ["o:1"] });
            session.UpdateSelection(new SelectionState { DocumentId = FirstDocumentId, ObjectIds = ["o:2"] });
            session.NotifyModelChanged();
            session.NotifyUnitsChanged();
            session.UpdateState(CreateState(FirstDocumentId, SecondDocumentId));
            session.UpdateState(CreateState());
        });

        // An ended task continues the test before the posted events
        await Task.Yield();

        // Assert
        await Assert.That(events).IsEquivalentTo(["1 documents", "selection o:1", "selection o:2", "model", "units", "2 documents", "0 documents"], CollectionOrdering.Matching);

        void AddEvent(string text)
        {
            events.Add(Environment.CurrentManagedThreadId == threadId ? text : "other thread");
        }
    }

    [Test]
    [TestExecutor<SeparateThreadTestExecutor>]
    public async Task RequestWindow_StateWaitsForUserInterfaceThread_ArrivesAfterState()
    {
        // Arrange
        var session = new RevitSession(SynchronizationContext.Current!);
        var request = new WindowRequest { DocumentId = FirstDocumentId, ObjectIds = [] };

        // Act
        Task.Run(() =>
        {
            session.UpdateState(CreateState(FirstDocumentId));
            session.RequestWindow(request);
        }).GetAwaiter().GetResult();

        var isRequestEarly = session.WindowRequests.TryRead(out _);
        await Task.Yield();

        // Assert
        await Assert.That(isRequestEarly).IsFalse();
        await Assert.That(session.State.Documents[0].Id).IsEqualTo(FirstDocumentId);
        await Assert.That(session.WindowRequests.TryRead(out var receivedRequest)).IsTrue();
        await Assert.That(receivedRequest).IsEqualTo(request);
    }

    private void Initialize(params string[] documentIds)
    {
        _session.Initialize(new InitializeResult
        {
            ProtocolVersion = "1.0",
            ProductVersion = "1.0.0",
            RevitVersion = "2027",
            Language = "ENU",
            Capabilities = [],
            Documents = CreateDocuments(documentIds),
            BackgroundColor = "#FFFFFF"
        }, processId: null);
    }

    private void Update(params string[] documentIds)
    {
        _session.UpdateState(CreateState(documentIds));
    }

    private static SessionState CreateState(params string[] documentIds)
    {
        return new SessionState { Documents = CreateDocuments(documentIds), BackgroundColor = "#FFFFFF" };
    }

    private static OpenDocument[] CreateDocuments(string[] documentIds)
    {
        return [..documentIds.Select((documentId, index) => new OpenDocument { Id = documentId, Name = $"Project{index}.rvt", IsActive = index == 0 })];
    }
}
