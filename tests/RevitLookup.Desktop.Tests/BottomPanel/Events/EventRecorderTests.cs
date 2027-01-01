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

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.BottomPanel;
using RevitLookup.Desktop.BottomPanel.Events;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Playground.Revit.Model.Documents;
using RevitLookup.Playground.Revit.Model.Editing;
using RevitLookup.Playground.Revit.Model.Events;
using RevitLookup.Testing.Timing;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.BottomPanel.Events;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class EventRecorderTests
{
    private const string DocumentChanged = "Autodesk.Revit.ApplicationServices.Application.DocumentChanged";
    private const string Idling = "Autodesk.Revit.UI.UIApplication.Idling";

    [Test]
    public async Task Record_IdleRevitWithDefaultSelection_AddsNoRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);

        // Act
        RaiseIdling(desktop, count: 1_000);
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        await window.WaitForEventsAsync(count: 2, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(events.Rows.Select(row => row.Name)).IsEquivalentTo(["DocumentSaved", "DocumentSaving"], CollectionOrdering.Matching);
            await Assert.That(desktop.Addin.Events.SubscribedNames.Select(name => name[(name.LastIndexOf('.') + 1)..])).DoesNotContain(name => name is "Idling" or "ProgressChanged");
        }
    }

    [Test]
    public async Task Record_ErrorOfAddin_ShowsReasonUntilNextAttempt(CancellationToken cancellationToken)
    {
        // Arrange
        FailingEvents? events = null;
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: desktop => desktop.Contracts = desktop.Contracts with { Events = events = new FailingEvents(desktop.Contracts.Events!) });
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.BottomPanel.OpenTab = BottomPanelTab.Events;
        ConnectedDesktop.RunJobs();
        var view = window.FindVisible<EventsView>().Single();

        // Act
        window.Click(view.FindVisible<ToggleButton>().Single());
        await window.WaitAsync(() => view.FindVisible<InfoBar>().Any(), cancellationToken);
        var message = view.FindVisible<InfoBar>().Single();
        var texts = (message.Title, message.Message);
        var isRecordingAfterFailure = window.BottomPanel.Events.IsRecording;
        events!.IsFailing = false;
        window.Click(message.FindVisible<Button>().Single());
        await window.WaitAsync(() => desktop.Addin.Events.SubscribedNames.Count > 1, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts).IsEqualTo(("Recording the events failed", FailingEvents.Message));
            await Assert.That(isRecordingAfterFailure).IsFalse();
            await Assert.That(window.BottomPanel.Events.IsRecording).IsTrue();
            await Assert.That(view.FindVisible<InfoBar>()).IsEmpty();
        }
    }

    [Test]
    public async Task IsRecording_RequestThatFailsAtOnce_ReturnsAfterChoiceOfPerson(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        using var recorder = new EventRecorder(new FailingEvents(desktop.Contracts.Events!), desktop.GetService<ObjectReader>(), desktop.GetService<RevitRequests>(), desktop.GetService<OpenObjects>(), desktop.GetService<RevitSession>(), desktop.GetService<SettingsFile<EventSettings>>(), TimeProvider.System, NullLogger<EventRecorder>.Instance);

        // Act
        recorder.IsRecording = true;
        var isRecordingAfterChoice = recorder.IsRecording;
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isRecordingAfterChoice).IsTrue();
            await Assert.That(recorder.IsRecording).IsFalse();
            await Assert.That(recorder.ErrorMessage).IsEqualTo(FailingEvents.Message);
        }
    }

    [Test]
    public async Task Record_ArgumentsReleasedBeforeReading_ShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => desktop.Contracts.Events!.Raised += (_, revitEvent) => desktop.Contracts.Inspection!.ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = [revitEvent.ObjectId] }, CancellationToken.None));
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);

        // Act
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        await window.WaitForEventsAsync(count: 2, cancellationToken);

        // Assert
        await Assert.That(events.Rows.Select(static row => (row.Name, row.Text))).IsEquivalentTo([("DocumentSaved", "Revit released the arguments"), ("DocumentSaving", "Revit released the arguments")], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Record_DocumentOpenedAfterStart_ShowsItsChange(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, prepare: static desktop => desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!));
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Application);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);

        // Act
        desktop.Addin.Revit.OpenDocument(ModelSize.Medium);
        ModelCommands.RenumberDoors(desktop.Addin.Revit);
        await window.WaitForEventsAsync(count: 3, cancellationToken);

        // Assert
        await Assert.That(events.Rows.Select(row => row.Name)).IsEquivalentTo(["DocumentChanged", "FailuresProcessing", "DocumentOpened"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Record_TransactionOfAddin_ShowsCommittingMethod(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);

        // Act
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        ModelCommands.RenumberDoors(desktop.Addin.Revit);
        await window.WaitForEventsAsync(count: 4, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(events.Rows[0].Caller).IsEqualTo("DoorTools.RenumberCommand.Execute");
            await Assert.That(events.Rows[0].Text).StartsWith("Renumber doors: ");
            await Assert.That(events.Rows[2].Caller).IsEqualTo("Revit");
        }
    }

    [Test]
    public async Task Record_EqualEventsWithoutArguments_ShowsOneRowWithCount(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        events.Filter.LoadCommand.Execute(null);
        await window.WaitAsync(() => events.Filter.Groups.Count > 0, cancellationToken);
        events.Filter.SelectAllCommand.Execute(null);
        await window.WaitAsync(() => desktop.Addin.Events.SubscribedNames.Contains(Idling), cancellationToken);

        // Act
        RaiseIdling(desktop, count: 3);
        await window.WaitForEventsAsync(count: 1, cancellationToken);
        RaiseIdling(desktop, count: 2);
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        RaiseIdling(desktop, count: 1);
        await window.WaitForEventsAsync(count: 4, cancellationToken);

        // Assert
        await Assert.That(events.Rows.Select(row => $"{row.Name} {row.CountText}")).IsEquivalentTo(["Idling ", "DocumentSaved ", "DocumentSaving ", "Idling ×5"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Record_EqualEvents_ReleasesArgumentsOfPreviousOnes(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        events.Filter.LoadCommand.Execute(null);
        await window.WaitAsync(() => events.Filter.Groups.Count > 0, cancellationToken);
        events.Filter.SelectAllCommand.Execute(null);
        await window.WaitAsync(() => desktop.Addin.Events.SubscribedNames.Contains(Idling), cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var openObjects = desktop.GetService<OpenObjects>();
        var openObjectCount = openObjects.Count;

        // Act
        RaiseIdling(desktop, count: 5);
        await window.WaitAsync(() => events.Rows is [{ Count: 5 }], cancellationToken);

        // Assert
        await Assert.That(openObjects.Count).IsEqualTo(openObjectCount + 1);
    }

    [Test]
    [Arguments(BottomPanelTab.Events)]
    [Arguments(null)]
    public async Task Record_SectionWithoutPanel_ContinuesRecording(BottomPanelTab? openTab, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.RecordEventsAsync(desktop, cancellationToken);
        window.BottomPanel.OpenTab = openTab;
        window.Open(Section.About);

        // Act
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        await window.WaitAsync(() => desktop.GetService<EventRecorder>().Rows.Count == 2, cancellationToken);
        window.Open(Section.Application);
        window.BottomPanel.OpenTab = BottomPanelTab.Events;

        // Assert
        await window.WaitForEventsAsync(count: 2, cancellationToken);
        await Assert.That(window.BottomPanel.Events.IsRecording).IsTrue();
    }

    [Test]
    public async Task Record_BurstOfEvents_UpdatesListOncePerInterval(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.RecordEventsAsync(desktop, cancellationToken);
        var recorder = desktop.GetService<EventRecorder>();
        var receivedCount = 0;
        var updateCount = 0;
        desktop.GetService<IEvents>().Raised += (_, _) => receivedCount++;
        recorder.RowsChanged += (_, _) => updateCount++;

        // Act
        desktop.Addin.Selection.Select([desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Walls")[0]]);
        await window.WaitAsync(() => updateCount == 1, cancellationToken);

        for (var save = 0; save < 50; save++)
        {
            desktop.Addin.Events.SaveDocument(isCanceled: false);
        }

        await window.WaitAsync(() => receivedCount == 101, cancellationToken);
        var countBeforeInterval = recorder.Rows.Count;
        timeProvider.Advance(TimeSpan.FromMilliseconds(100));
        await window.WaitAsync(() => recorder.Rows.Count == 101, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(countBeforeInterval).IsEqualTo(1).Because("only the first event appears without a delay");
            await Assert.That(updateCount).IsEqualTo(2);
        }
    }

    [Test]
    public async Task Record_MoreEventsThanLimit_RemovesOldestAndReleasesTheirArguments(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.RecordEventsAsync(desktop, cancellationToken);
        window.BottomPanel.OpenTab = null;
        var recorder = desktop.GetService<EventRecorder>();
        await window.WaitForRowsAsync(cancellationToken);
        var openObjects = desktop.GetService<OpenObjects>();
        var openObjectCount = openObjects.Count;
        var receivedCount = 0;
        RecordedEvent? lastEvent = null;
        desktop.GetService<IEvents>().Raised += (_, revitEvent) => (receivedCount, lastEvent) = (receivedCount + 1, revitEvent);

        // Act
        for (var save = 0; save < EventRecorder.MaxRowCount / 2 + 20; save++)
        {
            desktop.Addin.Events.SaveDocument(isCanceled: false);
        }

        await window.WaitAsync(() => receivedCount == EventRecorder.MaxRowCount + 40 && recorder.Rows.Count == EventRecorder.MaxRowCount, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recorder.Rows[0].Event).IsEqualTo(lastEvent);
            await Assert.That(openObjects.Count).IsEqualTo(openObjectCount + EventRecorder.MaxRowCount);
        }
    }

    [Test]
    public async Task Clear_ReadEvents_ReleasesTheirArguments(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var openObjects = desktop.GetService<OpenObjects>();
        var openObjectCount = openObjects.Count;
        ModelCommands.RenumberDoors(desktop.Addin.Revit);
        await window.WaitForEventsAsync(count: 2, cancellationToken);
        await window.WaitAsync(() => events.Arguments.Content?.Members.Any(member => member.Items.Any(item => !item.IsPending)) is true, cancellationToken);
        await window.WaitAsync(() => window.Explorer.Loader.Loading.IsCompleted, cancellationToken);
        var recordedObjectCount = openObjects.Count;

        // Act
        events.ClearCommand.Execute(null);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recordedObjectCount).IsGreaterThan(openObjectCount);
            await Assert.That(events.Rows).IsEmpty();
            await Assert.That(events.SelectedRow).IsNull();
            await Assert.That(openObjects.Count).IsEqualTo(openObjectCount);
        }
    }

    [Test]
    public async Task IsRecording_TurnedOff_RequestsOnlyModelChanges(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);

        var hasModelChanged = false;
        desktop.GetService<RevitSession>().ModelChanged += (_, _) => hasModelChanged = true;

        // Act
        events.IsRecording = false;
        await window.WaitAsync(() => desktop.Addin.Events.SubscribedNames.Count == 1, cancellationToken);
        ModelCommands.RenumberDoors(desktop.Addin.Revit);
        await window.WaitAsync(() => hasModelChanged, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(desktop.Addin.Events.SubscribedNames).IsEquivalentTo([DocumentChanged]);
            await Assert.That(events.Rows).IsEmpty();
        }
    }

    [Test]
    public async Task IsRecording_ClosedConnection_RemovesSubscription(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.RecordEventsAsync(desktop, cancellationToken);

        // Act
        desktop.CloseRevit();

        // Assert
        await Polling.WaitUntilAsync(() => desktop.Addin.Events.SubscribedNames.Count == 0, cancellationToken);
    }

    private static void RaiseIdling(ConnectedDesktop desktop, int count)
    {
        for (var index = 0; index < count; index++)
        {
            desktop.Addin.Events.Raise(new EmulatedEvent(Idling));
        }
    }
}
