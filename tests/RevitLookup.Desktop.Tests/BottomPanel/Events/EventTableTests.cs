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

using System.ComponentModel;
using RevitLookup.Desktop.BottomPanel;
using RevitLookup.Desktop.BottomPanel.Events;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Events;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.BottomPanel.Events;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class EventTableTests
{
    private static readonly string[] Names = ["DocumentOpened", "DocumentSaved", "FileExported", "DocumentClosing"];
    private static readonly string?[] Callers = ["DoorTools.RenumberCommand.Execute", null, "WallTools.JoinCommand.Execute"];

    [Test]
    [Arguments("Time")]
    [Arguments("Event")]
    [Arguments("Caller")]
    public async Task Header_ThreeClicks_SortsInBothDirectionsAndReturnsToOrderOfTime(string header, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RecordEventsAsync(desktop, count: 12, cancellationToken);
        var rows = window.BottomPanel.Events.Rows.ToArray();
        EventRow[] expectedRows = header switch
        {
            "Time" => [..rows.Reverse()],
            "Event" => [..rows.OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase)],
            _ => [..rows.OrderBy(row => row.Caller, StringComparer.OrdinalIgnoreCase)]
        };

        // Act
        var column = window.BottomTable.Columns.Single(column => column.Header as string == header);
        List<(ListSortDirection? Direction, EventRow[] Rows)> orders = [];

        for (var click = 0; click < 3; click++)
        {
            window.ClickHeader(header);
            orders.Add((column.SortDirection, ReadRows(window)));
        }

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(orders.Select(order => order.Direction)).IsEquivalentTo(new ListSortDirection?[] { ListSortDirection.Ascending, ListSortDirection.Descending, null }, CollectionOrdering.Matching);
            await Assert.That(orders[0].Rows).IsEquivalentTo(expectedRows, CollectionOrdering.Matching);
            await Assert.That(orders[1].Rows).IsEquivalentTo(expectedRows.Reverse(), CollectionOrdering.Matching);
            await Assert.That(orders[2].Rows).IsEquivalentTo(rows, CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments("Event")]
    [Arguments("Caller")]
    [Arguments("Time")]
    public async Task Sort_NewEvents_PreservesVisibleRowsAndSelection(string header, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RecordEventsAsync(desktop, count: 60, cancellationToken);
        window.ClickHeader(header);

        var middleRow = ReadRows(window)[37];
        window.BottomTable.ScrollIntoView(middleRow, column: null);
        ConnectedDesktop.Settle();
        window.ClickTableRow(middleRow);
        var visibleRows = window.VisibleTableRows;

        // Act
        RaiseEvents(desktop, count: 24);
        await window.WaitForEventsAsync(count: 84, cancellationToken);

        // Assert
        var expectedRows = ReadRows(window).Order(header switch
        {
            "Event" => (IComparer<EventRow>)EventRow.NameComparer,
            "Caller" => (IComparer<EventRow>)EventRow.CallerComparer,
            _ => (IComparer<EventRow>)EventRow.TimeComparer
        });

        using (Assert.Multiple())
        {
            await Assert.That(visibleRows).IsNotEmpty();
            await Assert.That(window.VisibleTableRows).IsEquivalentTo(visibleRows, CollectionOrdering.Matching);
            await Assert.That(window.BottomPanel.Events.SelectedRow).IsEqualTo(middleRow);
            await Assert.That(window.BottomTable.SelectedItem).IsEqualTo(middleRow);
            await Assert.That(ReadRows(window)).IsEquivalentTo(expectedRows, CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Sort_NewestEventIsSelected_FollowsNewEventsOnlyInOrderOfTime(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RecordEventsAsync(desktop, count: 4, cancellationToken);
        var events = window.BottomPanel.Events;
        var selectedRow = events.SelectedRow;

        // Act
        window.ClickHeader("Event");
        RaiseEvents(desktop, count: 1);
        await window.WaitForEventsAsync(count: 5, cancellationToken);
        var rowInOtherOrder = events.SelectedRow;
        window.ClickHeader("Event", count: 2);
        window.ClickTableRow(events.Rows[0]);
        RaiseEvents(desktop, count: 1);
        await window.WaitForEventsAsync(count: 6, cancellationToken);

        // Assert
        await Assert.That(selectedRow).IsNotNull();
        await Assert.That(rowInOtherOrder).IsEqualTo(selectedRow);
        await Assert.That(events.SelectedRow).IsEqualTo(events.Rows[0]);
    }

    [Test]
    public async Task Sort_OtherTab_ReturnsToOrderOfTimeAndFollowsNewEvents(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RecordEventsAsync(desktop, count: 4, cancellationToken);
        var events = window.BottomPanel.Events;
        window.ClickHeader("Event");

        // Act
        window.OpenProfiler();
        window.BottomPanel.OpenTab = BottomPanelTab.Events;
        ConnectedDesktop.Settle();
        RaiseEvents(desktop, count: 1);
        await window.WaitForEventsAsync(count: 5, cancellationToken);

        // Assert
        await Assert.That(ReadRows(window)).IsEquivalentTo(events.Rows, CollectionOrdering.Matching);
        await Assert.That(events.SelectedRow).IsEqualTo(events.Rows[0]);
    }

    [Test]
    public async Task Search_SortedTable_PreservesOrder(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RecordEventsAsync(desktop, count: 12, cancellationToken);
        window.ClickHeader("Event");

        // Act
        window.BottomPanel.Events.SearchText = "document";
        ConnectedDesktop.Settle();

        // Assert
        var names = ReadRows(window).Select(row => row.Name).ToArray();

        await Assert.That(names).Count().IsEqualTo(9);
        await Assert.That(names).IsEquivalentTo(names.Order(StringComparer.OrdinalIgnoreCase), CollectionOrdering.Matching);
    }

    private static async Task<LookupWindow> RecordEventsAsync(ConnectedDesktop desktop, int count, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 1200, height: 800);
        await window.RecordEventsAsync(desktop, cancellationToken);
        RaiseEvents(desktop, count);
        await window.WaitForEventsAsync(count, cancellationToken);

        return window;
    }

    private static void RaiseEvents(ConnectedDesktop desktop, int count)
    {
        for (var index = 0; index < count; index++)
        {
            desktop.Addin.Events.Raise(new EmulatedEvent($"Autodesk.Revit.ApplicationServices.Application.{Names[index % Names.Length]}") { CalledFrom = Callers[index % Callers.Length] });
        }
    }

    private static EventRow[] ReadRows(LookupWindow window)
    {
        return window.BottomTable.CollectionView.Cast<EventRow>().ToArray();
    }
}
