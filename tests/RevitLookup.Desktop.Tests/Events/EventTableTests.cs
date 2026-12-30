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
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using RevitLookup.Desktop.Events;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Windows.BottomPanel;
using RevitLookup.Playground.Revit.Events;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Events;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class EventTableTests
{
    private const string LongName = "DocumentSynchronizedWithCentral";

    private static readonly string[] Names = [LongName, "DocumentSaved", "FileExported", "DocumentClosing"];
    private static readonly string?[] Callers = ["DoorTools.RenumberCommand.Execute", null, "WallTools.JoinCommand.Execute"];

    [Test]
    [Arguments(800, false)]
    [Arguments(800, true)]
    [Arguments(1200, false)]
    [Arguments(1200, true)]
    public async Task Splitter_LongestWayInEachDirection_PreservesMinimumOfEachHalf(int width, bool hasKeyboard, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RecordEventsAsync(desktop, count: 12, cancellationToken);
        window.Resize(width, height: 800);
        var splitter = window.FindVisible<EventsView>().Single().FindVisible<GridSplitter>().Single();
        var sufficientTableWidth = window.BottomTable.Columns.Sum(column => column.MinWidth);

        // Act
        window.MoveSplitter(splitter, new Vector(-width, 0), hasKeyboard);
        var (tableWidthAtLeft, argumentsWidthAtLeft) = ReadWidths(window);
        window.MoveSplitter(splitter, new Vector(width, 0), hasKeyboard);
        var (tableWidthAtRight, argumentsWidthAtRight) = ReadWidths(window);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(tableWidthAtLeft).IsEqualTo(sufficientTableWidth);
            await Assert.That(argumentsWidthAtRight).IsEqualTo(170);
            await Assert.That(tableWidthAtLeft + argumentsWidthAtLeft).IsEqualTo(tableWidthAtRight + argumentsWidthAtRight);
        }
    }

    [Test]
    public async Task Splitter_WidthOfPersonInSmallerWindow_ReturnsInLargerWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RecordEventsAsync(desktop, count: 12, cancellationToken);
        window.Resize(width: 1200, height: 800);
        window.MoveSplitter(window.FindVisible<EventsView>().Single().FindVisible<GridSplitter>().Single(), new Vector(-100, 0), hasKeyboard: false);
        var chosenWidth = ReadWidths(window).Arguments;

        // Act
        window.Resize(width: 800, height: 800);
        var limitedWidth = ReadWidths(window).Arguments;
        window.Resize(width: 1200, height: 800);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(chosenWidth).IsEqualTo(372 + 100);
            await Assert.That(limitedWidth).IsLessThan(chosenWidth);
            await Assert.That(ReadWidths(window).Arguments).IsEqualTo(chosenWidth);
        }
    }

    [Test]
    public async Task Resize_SmallestWindowWithMenu_ShowsEachColumnWithoutScrollBar(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RecordEventsAsync(desktop, count: 40, cancellationToken);

        // Act
        window.Resize(window.MinWidth, window.MinHeight);
        await window.OpenMenuAsync(cancellationToken);

        // Assert
        var table = window.BottomTable;
        var cutTexts = table.FindVisible<DataGridCell>().SelectMany(cell => cell.FindVisible<TextBlock>()).Where(text => text.TextLayout.TextLines[0].HasCollapsed).ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(table.FindVisible<ScrollBar>().Select(bar => bar.Orientation)).DoesNotContain(Avalonia.Layout.Orientation.Horizontal);
            await Assert.That(table.Columns.Sum(column => column.ActualWidth)).IsEqualTo(table.Bounds.Width);
            await Assert.That(table.FindVisible<DataGridColumnHeader>().SelectMany(header => header.FindVisible<TextBlock>())).All(text => !text.TextLayout.TextLines[0].HasCollapsed);
            await Assert.That(cutTexts.Select(text => text.Text)).Contains(LongName);
            await Assert.That(cutTexts).All(text => text.GetSelfAndVisualAncestors().OfType<Control>().Select(ToolTip.GetTip).OfType<string>().First().Contains(text.Text!));
        }
    }

    [Test]
    public async Task Resize_WideWindow_ShowsWholeCallers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RecordEventsAsync(desktop, count: 12, cancellationToken);

        // Act
        window.Resize(width: 1920, height: 800);

        // Assert
        var callers = window.BottomTable.FindVisible<TextBlock>().Where(text => Callers.Contains(text.Text)).ToArray();

        await Assert.That(callers).IsNotEmpty().And.All(caller => !caller.TextLayout.TextLines[0].HasCollapsed);
    }

    [Test]
    public async Task Select_EventsWithAndWithoutArguments_PreservesWidths(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Resize(width: 800, height: 800);
        var events = await window.RecordEventsAsync(desktop, cancellationToken);
        desktop.Addin.Events.SaveDocument(isCanceled: true);
        desktop.Addin.Events.ExportView(hasFailed: false);
        await window.WaitForEventsAsync(count: 4, cancellationToken);
        window.ClickTableRow(events.Rows[0]);
        List<double[]> widths = [];

        // Act
        for (var row = 0; row < events.Rows.Count; row++)
        {
            widths.Add([ReadWidths(window).Arguments, .. window.BottomTable.Columns.Select(column => column.ActualWidth)]);
            window.Press(PhysicalKey.ArrowDown);
        }

        // Assert
        await Assert.That(events.SelectedRow).IsEqualTo(events.Rows[^1]);
        await Assert.That(widths).All(rowWidths => rowWidths.SequenceEqual(widths[0]));
    }

    [Test]
    public async Task Header_DragAndDoubleClickOfBorder_ChangesWidthOfColumn(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await RecordEventsAsync(desktop, count: 12, cancellationToken);
        window.Resize(width: 1200, height: 800);
        var column = window.BottomTable.Columns[1];
        var width = column.ActualWidth;

        // Act
        window.Drag(GetBorder(window, "Event"), new Vector(-1200, 0));
        var smallestWidth = column.ActualWidth;
        var border = GetBorder(window, "Event");
        window.MouseDown(border, MouseButton.Left);
        window.MouseUp(border, MouseButton.Left);
        window.MouseDown(border, MouseButton.Left);
        window.MouseUp(border, MouseButton.Left);
        ConnectedDesktop.Settle();

        // Assert
        var longName = window.BottomTable.FindVisible<TextBlock>().First(text => text.Text is LongName);

        using (Assert.Multiple())
        {
            await Assert.That(smallestWidth).IsLessThan(width).And.IsEqualTo(column.MinWidth);
            await Assert.That(column.ActualWidth).IsGreaterThan(width);
            await Assert.That(longName.TextLayout.TextLines[0].HasCollapsed).IsFalse();
            await Assert.That(window.BottomTable.Columns.Sum(tableColumn => tableColumn.ActualWidth)).IsEqualTo(window.BottomTable.Bounds.Width);
        }
    }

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
        var expectedRows = header switch
        {
            "Time" => rows.Reverse(),
            "Event" => rows.OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase),
            _ => rows.OrderBy(row => row.Caller, StringComparer.OrdinalIgnoreCase)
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

        // The place of each new event is outside the visible rows
        var middleRow = ReadRows(window)[37];
        window.BottomTable.ScrollIntoView(middleRow, column: null);
        ConnectedDesktop.Settle();
        window.ClickTableRow(middleRow);
        var places = ReadPlaces(window);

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
            await Assert.That(places).IsNotEmpty();
            await Assert.That(ReadPlaces(window).Where(place => places.ContainsKey(place.Key))).IsEquivalentTo(places);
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

    private static async Task<MainWindow> RecordEventsAsync(ConnectedDesktop desktop, int count, CancellationToken cancellationToken)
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

    private static (double Table, double Arguments) ReadWidths(MainWindow window)
    {
        return (window.BottomTable.Bounds.Width, window.FindVisible<EventArgumentsView>().Single().Bounds.Width);
    }

    private static EventRow[] ReadRows(MainWindow window)
    {
        return window.BottomTable.CollectionView.Cast<EventRow>().ToArray();
    }

    private static Dictionary<EventRow, double> ReadPlaces(MainWindow window)
    {
        var table = window.GetPlace(window.BottomTable);

        return window.BottomTable.FindVisible<DataGridRow>().Where(row => table.Contains(window.GetPlace(row))).ToDictionary(row => (EventRow)row.DataContext!, row => window.GetPlace(row).Y);
    }

    private static Point GetBorder(MainWindow window, string header)
    {
        var place = window.GetPlace(window.FindHeader(header));

        return new Point(place.Right - 2, place.Center.Y);
    }
}
