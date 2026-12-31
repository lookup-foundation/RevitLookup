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
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Profiler;
using RevitLookup.Desktop.Tests.Events;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Profiler;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ProfilerViewTests
{
    [Test]
    public async Task Show_OpenObject_SortsEvaluatedMembersByTime(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var evaluatedMembers = window.Members.Where(member => member.Member.ComputationMilliseconds is not null).ToArray();

        // Act
        var profiler = window.OpenProfiler();

        // Assert
        var slowestMember = evaluatedMembers.MaxBy(member => member.Member.ComputationMilliseconds)!;

        using (Assert.Multiple())
        {
            await Assert.That(profiler.Members.Select(member => member.Row)).IsEquivalentTo(evaluatedMembers);
            await Assert.That(profiler.Members.Select(member => member.Milliseconds)).IsInDescendingOrder();
            await Assert.That(profiler.Members[0].Row).IsEqualTo(slowestMember);
            await Assert.That(profiler.Members[0].SlowestFraction).IsEqualTo(1);
            await Assert.That(profiler.Members.Sum(member => member.TotalFraction)).IsBetween(0.999, 1.001);
            await Assert.That(profiler.Members[0].AllocatedBytes).IsEqualTo(slowestMember.Member.AllocatedBytes);
            await Assert.That(window.BottomTable.FindVisible<ProgressBar>().Max(bar => bar.Value)).IsEqualTo(1);
        }
    }

    [Test]
    public async Task Show_EvaluatedMembers_SendsNoRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var readCount = desktop.Requests!.Count("inspection/readMembers");
        var evaluationCount = desktop.Requests.Count("inspection/evaluate");

        // Act
        var profiler = window.OpenProfiler();
        window.Resize(width: 1000, height: 900);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(profiler.Members).IsNotEmpty();
            await Assert.That(readCount).IsGreaterThan(0);
            await Assert.That(desktop.Requests.Count("inspection/readMembers")).IsEqualTo(readCount);
            await Assert.That(desktop.Requests.Count("inspection/evaluate")).IsEqualTo(evaluationCount);
        }
    }

    [Test]
    public async Task Click_MemberHiddenByFilter_SelectsItInList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        window.Inspector.CurrentStep!.SearchText = "Flipped";
        ConnectedDesktop.Settle();
        var member = profiler.Members.First(member => member.Name is not "Flipped");

        // Act
        window.ClickTableRow(member);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Inspector.CurrentStep!.SelectedRow).IsEqualTo(member.Row);
            await Assert.That(window.VisibleRows).Contains(member.Row);
            await Assert.That(window.Inspector.CurrentStep).IsTypeOf<MembersStep>();
        }
    }

    [Test]
    public async Task Show_OtherObject_ReplacesMembers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        var level = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Levels")[0];

        // Act
        desktop.Addin.Selection.Select([level]);
        await window.WaitAsync(() => window.OpenedObject?.Element?.ElementId == level.Id, cancellationToken);
        await window.WaitForSummaryAsync(cancellationToken);

        // Assert
        await Assert.That(profiler.Members.Select(member => member.Row)).IsEquivalentTo(window.Members.Where(member => member.Member.ComputationMilliseconds is not null));
    }

    [Test]
    public async Task Show_NoObject_ShowsEmptyState(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);

        // Act
        window.OpenProfiler();

        // Assert
        await Assert.That(window.FindVisible<ProfilerView>().Single().FindVisible<EmptyState>().Single().Header).IsEqualTo("No evaluated members");
    }

    [Test]
    [Arguments("Member", ListSortDirection.Ascending)]
    [Arguments("% of total time", ListSortDirection.Descending)]
    [Arguments("Allocated size", ListSortDirection.Descending)]
    public async Task Header_TwoClicks_SortsInBothDirections(string header, ListSortDirection firstDirection, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        var expectedValues = ReadValues(profiler, header).Order().ToArray();

        // Act
        List<(ListSortDirection? Direction, int DirectionCount, IComparable[] Values)> orders = [];

        for (var click = 0; click < 2; click++)
        {
            window.ClickHeader(header);
            orders.Add((window.BottomTable.Columns.Single(column => column.Header as string == header).SortDirection, window.BottomTable.Columns.Count(column => column.SortDirection is not null), ReadValues(profiler, header)));
        }

        // Assert
        var visibleMembers = window.BottomTable.FindVisible<DataGridRow>().OrderBy(row => window.GetPlace(row).Y).Select(row => row.DataContext).OfType<ProfiledMember>().ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(orders[0].Direction).IsEqualTo(firstDirection);
            await Assert.That(orders[1].Direction).IsNotNull().And.IsNotEqualTo(firstDirection);
            await Assert.That(orders.Select(order => order.DirectionCount)).All(count => count == 1);
            await Assert.That(orders.Single(order => order.Direction is ListSortDirection.Ascending).Values).IsEquivalentTo(expectedValues, CollectionOrdering.Matching);
            await Assert.That(orders.Single(order => order.Direction is ListSortDirection.Descending).Values).IsEquivalentTo(expectedValues.Reverse(), CollectionOrdering.Matching);
            await Assert.That(visibleMembers).IsNotEmpty().And.IsEquivalentTo(profiler.Members.Take(visibleMembers.Length), CollectionOrdering.Matching);
        }
    }

    [Test]
    public async Task Show_NewWindow_SortsByTimeAndShowsDirection(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);

        // Act
        window.OpenProfiler();

        // Assert
        var sortedColumn = window.BottomTable.Columns.Single(column => column.SortDirection is not null);

        await Assert.That(sortedColumn.Header).IsEqualTo("Time");
        await Assert.That(sortedColumn.SortDirection).IsEqualTo(ListSortDirection.Descending);
    }

    [Test]
    public async Task Header_ClickWithSelectedMember_SelectsSameMember(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        window.ClickTableRow(profiler.Members[1]);
        var selectedRow = profiler.SelectedMember!.Row;

        // Act
        window.ClickHeader("Member");

        // Assert
        await Assert.That(profiler.SelectedMember!.Row).IsEqualTo(selectedRow);
        await Assert.That(window.BottomTable.SelectedItem).IsEqualTo(profiler.SelectedMember);
    }

    [Test]
    public async Task Show_OtherObject_PreservesSorting(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        var profiler = window.OpenProfiler();
        window.ClickHeader("Member");
        var level = desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Levels")[0];

        // Act
        desktop.Addin.Selection.Select([level]);
        await window.WaitAsync(() => window.OpenedObject?.Element?.ElementId == level.Id, cancellationToken);
        await window.WaitForSummaryAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(profiler.Members).Count().IsGreaterThan(1);
            await Assert.That(profiler.Members).IsEquivalentTo(profiler.Members.OrderBy(member => member.Name, StringComparer.OrdinalIgnoreCase), CollectionOrdering.Matching);
            await Assert.That(window.BottomTable.Columns[0].SortDirection).IsEqualTo(ListSortDirection.Ascending);
        }
    }

    [Test]
    public async Task Resize_WideWindow_ShowsWholeNames(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        window.OpenProfiler();
        var column = window.BottomTable.Columns[0];

        // Act
        window.Resize(window.MinWidth, window.MinHeight);
        var smallestWidth = column.ActualWidth;
        window.Resize(width: 1920, height: 800);

        // Assert
        await Assert.That(column.ActualWidth).IsGreaterThan(smallestWidth);
        await Assert.That(window.BottomTable.FindVisible<DataGridRow>().SelectMany(static row => row.FindVisible<TextBlock>())).All(static text => !text.TextLayout.TextLines[0].HasCollapsed);
    }

    [Test]
    public async Task Resize_SmallestWindowWithMenu_ShowsWholeHeaders(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenWallAsync(desktop, cancellationToken);
        window.OpenProfiler();

        // Act
        window.Resize(window.MinWidth, window.MinHeight);
        await window.OpenMenuAsync(cancellationToken);

        // Assert
        await Assert.That(window.BottomTable.FindVisible<DataGridColumnHeader>().SelectMany(header => header.FindVisible<TextBlock>())).All(text => !text.TextLayout.TextLines[0].HasCollapsed);
        await Assert.That(window.BottomTable.Columns.Sum(column => column.ActualWidth)).IsEqualTo(window.BottomTable.Bounds.Width);
    }

    private static IComparable[] ReadValues(ProfilerViewModel profiler, string header)
    {
        return header switch
        {
            "Member" => profiler.Members.Select(IComparable (member) => member.Name.ToUpperInvariant()).ToArray(),
            "Allocated size" => profiler.Members.Select(IComparable (member) => member.AllocatedBytes!.Value).ToArray(),
            _ => profiler.Members.Select(IComparable (member) => member.Milliseconds).ToArray()
        };
    }

    private static async Task<MainWindow> OpenWallAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Walls")[0]);
        await window.WaitForSummaryAsync(cancellationToken);

        return window;
    }
}
