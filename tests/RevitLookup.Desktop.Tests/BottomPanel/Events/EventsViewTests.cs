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
using Avalonia.Headless;
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.BottomPanel;
using RevitLookup.Desktop.BottomPanel.Events;
using RevitLookup.Desktop.BottomPanel.Events.Arguments;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Settings;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Editing;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.BottomPanel.Events;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class EventsViewTests
{
    [Test]
    public async Task Show_CanceledAndFailedOperations_MarksTheirEvents(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 1000);
        await window.RecordEventsAsync(desktop, cancellationToken);

        // Act
        desktop.Addin.Events.SaveDocument(isCanceled: true);
        desktop.Addin.Events.ExportView(hasFailed: true);
        await window.WaitForEventsAsync(count: 4, cancellationToken);

        // Assert
        var badges = window.BottomTable.FindVisible<Badge>().ToDictionary(badge => ((EventRow)badge.DataContext!).Name, badge => string.Join(" ", badge.Classes.Where(name => name is "caution" or "critical")));

        using (Assert.Multiple())
        {
            await Assert.That(badges["DocumentSaving"]).IsEqualTo("caution");
            await Assert.That(badges["DocumentSaved"]).IsEqualTo("caution");
            await Assert.That(badges["FileExporting"]).IsEqualTo(string.Empty);
            await Assert.That(badges["FileExported"]).IsEqualTo("critical");
        }
    }

    [Test]
    public async Task Show_SelectedEvent_ShowsValuesAndItemsOfItsArguments(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);

        // Act
        ModelCommands.RenumberDoors(desktop.Addin.Revit);
        await window.WaitForEventsAsync(count: 2, cancellationToken);
        await window.WaitAsync(() => events.Arguments.Content?.Members.Any(member => member.Items.Any(item => !item.IsPending)) is true, cancellationToken);

        // Assert
        var elements = events.Arguments.Content!.Members.Single(member => member.Name is "GetModifiedElementIds()");
        var doorCount = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Doors").GroupBy(static door => door.Level).First().Count();

        using (Assert.Multiple())
        {
            await Assert.That(events.SelectedRow).IsEqualTo(events.Rows[0]);
            await Assert.That(elements.Items.Count).IsEqualTo(12);
            await Assert.That(elements.Items).All(item => item.OpenCommand.CanExecute(null));
            await Assert.That(elements.OtherItemsText).IsEqualTo($"And {doorCount - elements.Items.Count} more");
        }
    }

    [Test]
    [Arguments(0)]
    [Arguments(1)]
    [Arguments(10)]
    [Arguments(100)]
    public async Task Select_NextEvent_ShowsPreviousAndCompleteNextOne(int responseMilliseconds, CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var (events, nextRow) = await RecordTwoOperationsAsync(desktop, window, timeProvider, cancellationToken);
        await desktop.ChangeDelayAsync(TimeSpan.FromMilliseconds(responseMilliseconds), cancellationToken);
        var recorder = CreateRecorder(events, timeProvider);

        // Act
        recorder.Record(TimeSpan.FromSeconds(1), () => events.SelectedRow = nextRow);

        // Assert
        await Assert.That(recorder.Frames.Select(frame => $"{frame.Content.Event}: {frame.Content.ItemCount} items, {frame.Content.PendingItemCount} pending")).IsEquivalentTo(["DocumentSaving: 0 items, 0 pending", "DocumentChanged: 13 items, 0 pending"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Select_NextEventWithSlowResponse_ShowsPlacesOfItemsAfterDelay(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var (events, nextRow) = await RecordTwoOperationsAsync(desktop, window, timeProvider, cancellationToken);
        await desktop.ChangeDelayAsync(TimeSpan.FromSeconds(1), cancellationToken);
        var recorder = CreateRecorder(events, timeProvider);

        // Act
        recorder.Record(TimeSpan.FromSeconds(2), () => events.SelectedRow = nextRow);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(recorder.Frames.Select(frame => $"{frame.Content.Event}: {frame.Content.ItemCount} items, {frame.Content.PendingItemCount} pending")).IsEquivalentTo(["DocumentSaving: 0 items, 0 pending", "DocumentChanged: 13 items, 13 pending", "DocumentChanged: 13 items, 0 pending"], CollectionOrdering.Matching);
            await Assert.That(recorder.Frames[1].Time).IsEqualTo(ContentDelays.Replacement);
        }
    }

    [Test]
    public async Task DecimalDigitCount_Change_UpdatesArgumentsAndTheirItems(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        ModelCommands.RenumberDoors(desktop.Addin.Revit);
        await window.WaitForEventsAsync(count: 2, cancellationToken);

        // Act
        desktop.GetService<SettingsFile<GeneralSettings>>().Update(settings => settings with { DecimalDigitCount = 2 });
        await window.WaitAsync(() => events.Arguments.Content?.Members.Any(member => member.Items.Any(item => !item.IsPending)) is true, cancellationToken);

        // Assert
        var values = events.Arguments.Content!.Members.SelectMany(member => member.Items.Prepend(member.Value));

        await Assert.That(values).All(value => value.Content.NumberFormat.DecimalDigitCount is 2);
    }

    [Test]
    [Arguments(PhysicalKey.Enter)]
    [Arguments(null)]
    public async Task Open_EventByKeyOrDoubleClick_ShowsItsArguments(PhysicalKey? key, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        await window.WaitForEventsAsync(count: 2, cancellationToken);
        var row = events.Rows[1];

        // Act
        if (key is { } openKey)
        {
            window.ClickTableRow(row);
            window.Press(openKey);
        }
        else
        {
            window.ClickTableRow(row, count: 2);
        }

        // Assert
        await window.WaitAsync(() => window.Members.Count > 0 && window.Members.All(member => !member.IsUnread), cancellationToken);
        await Assert.That(window.Inspector.Path.Select(step => step.Target.Name)).IsEquivalentTo(["DocumentSaving"], CollectionOrdering.Matching);
        await Assert.That(window.GetMember("Cancellable").Text).IsEqualTo("true");
    }

    [Test]
    public async Task Open_ValueOfArguments_ShowsObjectAfterArguments(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.RecordEventsAsync(desktop, cancellationToken);
        desktop.Addin.Events.ExportView(hasFailed: false);
        await window.WaitForEventsAsync(count: 2, cancellationToken);

        await window.WaitAsync(() => window.FindVisible<EventArgumentsView>().SingleOrDefault()?.FindVisible<Button>().Count() is 1, cancellationToken);

        // Act
        window.Click(window.FindVisible<EventArgumentsView>().Single().FindVisible<Button>().Single());

        // Assert
        await window.WaitAsync(() => window.Members.Count > 0 && window.Members.All(member => !member.IsUnread), cancellationToken);
        await Assert.That(window.Inspector.Path.Select(step => step.Target.Name)).IsEquivalentTo(["FileExported", "Document"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Open_EventInModelWithoutDocument_OpensSectionApplication(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Model);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!);
        await window.WaitForEventsAsync(count: 1, cancellationToken);

        // Act
        window.ClickTableRow(events.Rows[0], count: 2);

        // Assert
        await Assert.That(window.ViewModel.Section).IsEqualTo(Section.Application);
        await window.WaitAsync(() => window.Members.Count > 0 && window.Members.All(member => !member.IsUnread), cancellationToken);
        await Assert.That(window.Inspector.Path.Single().Target.Name).IsEqualTo("DocumentClosed");
    }

    [Test]
    public async Task Select_OlderEvent_RemainsSelectedAfterNewEvents(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        await window.WaitForEventsAsync(count: 2, cancellationToken);
        var selectedRow = events.Rows[1];

        // Act
        window.ClickTableRow(selectedRow);
        desktop.Addin.Events.ExportView(hasFailed: false);
        await window.WaitForEventsAsync(count: 4, cancellationToken);

        // Assert
        await Assert.That(events.SelectedRow).IsEqualTo(selectedRow);
        await Assert.That(window.BottomTable.SelectedItem).IsEqualTo(selectedRow);
    }

    [Test]
    public async Task Search_TextOfArguments_FindsUnreadEvents(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        window.BottomPanel.OpenTab = null;
        ModelCommands.RenumberDoors(desktop.Addin.Revit);

        for (var save = 0; save < 20; save++)
        {
            desktop.Addin.Events.SaveDocument(isCanceled: false);
        }

        await window.WaitAsync(() => events.Rows.Count == 42, cancellationToken);
        window.BottomPanel.OpenTab = BottomPanelTab.Events;
        await window.WaitForEventsAsync(count: 42, cancellationToken);
        var isUnread = events.Rows[^1].IsUnread;

        // Act
        window.BottomTable.Focus();
        window.Press(PhysicalKey.F, RawInputModifiers.Control);
        window.KeyTextInput("renumber doors");
        await window.WaitForEventsAsync(count: 1, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isUnread).IsTrue();
            await Assert.That(events.Rows[0].Name).IsEqualTo("DocumentChanged");
        }
    }

    [Test]
    [Arguments(false)]
    [Arguments(true)]
    public async Task PressEscape_OpenSearch_ClosesSearchAndFocusesTable(bool isTableFocused, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        await window.WaitForEventsAsync(count: 2, cancellationToken);
        window.BottomTable.Focus();
        window.Press(PhysicalKey.F, RawInputModifiers.Control);
        window.KeyTextInput("saving");
        await window.WaitForEventsAsync(count: 1, cancellationToken);

        if (isTableFocused)
        {
            window.Press(PhysicalKey.Enter);
        }

        var isOpenBefore = events.IsSearchOpen;

        // Act
        window.Press(PhysicalKey.Escape);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isOpenBefore).IsTrue();
            await Assert.That(events.IsSearchOpen).IsFalse();
            await Assert.That(events.Rows.Count).IsEqualTo(2);
            await Assert.That(window.BottomTable.IsKeyboardFocusWithin).IsTrue();
        }
    }

    [Test]
    public async Task Table_EscapeWithoutSearch_IsUnhandled(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.RecordEventsAsync(desktop, cancellationToken);
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        await window.WaitForEventsAsync(count: 2, cancellationToken);
        var isHandled = true;
        window.AddHandler(InputElement.KeyDownEvent, (_, eventArgs) => isHandled = eventArgs.Handled, handledEventsToo: true);
        window.BottomTable.Focus();

        // Act
        window.Press(PhysicalKey.Escape);

        // Assert
        await Assert.That(isHandled).IsFalse();
    }

    [Test]
    public async Task Select_EventWithReleasedArguments_ShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        ModelCommands.RenumberDoors(desktop.Addin.Revit);
        await window.WaitForEventsAsync(count: 2, cancellationToken);
        await window.WaitAsync(() => events.Arguments.Content?.Members.Any(member => member.Items.Any(item => !item.IsPending)) is true, cancellationToken);
        events.SelectedRow = events.Rows[1];

        // Act
        await desktop.GetService<IInspection>().ReleaseAsync(new ReleaseObjectsRequest { ObjectIds = [events.Rows[0].Event.ObjectId] }, cancellationToken);
        events.SelectedRow = events.Rows[0];
        await window.WaitAsync(() => window.FindVisible<InfoBar>().Any(), cancellationToken);

        // Assert
        var message = window.FindVisible<InfoBar>().Single();
        await Assert.That((message.Title, message.Message)).IsEqualTo(("Reading the items failed", "Revit released the arguments"));
    }

    [Test]
    public async Task Show_DocumentClosedBeforeReading_ShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        window.BottomPanel.OpenTab = null;
        ModelCommands.RenumberDoors(desktop.Addin.Revit);
        await window.WaitAsync(() => desktop.GetService<EventRecorder>().Rows.Count == 2, cancellationToken);

        // Act
        desktop.Addin.Revit.CloseDocument(desktop.Addin.Revit.Session.ActiveDocument!);
        window.Open(Section.Application);
        window.BottomPanel.OpenTab = BottomPanelTab.Events;
        await window.WaitForEventsAsync(count: 3, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(events.Rows.Select(row => row.Name)).IsEquivalentTo(["DocumentClosed", "DocumentChanged", "FailuresProcessing"], CollectionOrdering.Matching);
            await Assert.That(events.Rows[1].Text).IsEqualTo("The document is closed");
        }
    }

    private static FrameRecorder<(string? Event, int ItemCount, int PendingItemCount)> CreateRecorder(EventsViewModel events, FakeTimeProvider timeProvider)
    {
        return new FrameRecorder<(string? Event, int ItemCount, int PendingItemCount)>(timeProvider, () =>
        {
            var items = events.Arguments.Content?.Members.SelectMany(member => member.Items).ToArray() ?? [];

            return (events.Arguments.Content?.Row.Name, items.Length, items.Count(item => item.IsPending));
        });
    }

    private static async Task<(EventsViewModel Events, EventRow NextRow)> RecordTwoOperationsAsync(ConnectedDesktop desktop, LookupWindow window, FakeTimeProvider timeProvider, CancellationToken cancellationToken)
    {
        window.Resize(width: 1200, height: 1000);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        desktop.Addin.Events.SaveDocument(isCanceled: false);
        ModelCommands.RenumberDoors(desktop.Addin.Revit);

        await window.WaitAsync(() =>
        {
            timeProvider.Advance(TimeSpan.FromSeconds(1));

            return events.Rows.Count == 4 && events.Rows.All(row => !row.IsUnread);
        }, cancellationToken);

        events.SelectedRow = events.Rows.Single(row => row.Name is "DocumentSaving");
        ConnectedDesktop.RunJobs();

        return (events, events.Rows.Single(row => row.Name is "DocumentChanged"));
    }
}
