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

using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Comparison.Table.Columns;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Members.Filters;
using RevitLookup.Desktop.Tests.Objects.Menus;
using RevitLookup.Desktop.Windows;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison.Table;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ObjectTableViewTests
{
    private const int ObjectCount = 40;

    [Test]
    public async Task Click_HeaderOfLength_SortsNumbers(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);

        var member = window.Comparison.Table.Columns.Single(member => member.Name == "Length");

        // Act
        window.Click(window.ShowColumn("Length").FindVisible<TextBlock>().First());
        var ascendingNumbers = GetNumbers();
        var ascendingTexts = window.Comparison.Objects.Select(row => window.Comparison.ComparedObjects.FindValue(row, member)!.Text!).ToArray();
        window.Click(window.ShowColumn("Length").FindVisible<TextBlock>().First());
        var descendingNumbers = GetNumbers();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(ascendingNumbers).IsInOrder();
            await Assert.That(ascendingNumbers.Distinct()).Count().IsGreaterThan(10);
            await Assert.That(ascendingTexts).IsNotEquivalentTo(ascendingTexts.Order(StringComparer.Ordinal), CollectionOrdering.Matching).Because("the order of the texts differs from the order of the numbers");
            await Assert.That(descendingNumbers).IsInDescendingOrder();
        }

        double[] GetNumbers()
        {
            return [.. window.GetCells("Length").Select(cell => ((QuantityValue)cell.Value!.Member.Value!).Value)];
        }
    }

    [Test]
    public async Task Open_Set_ShowsOnlyDifferentMembersInOrderOfList(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);

        // Act
        var window = await OpenTableAsync(desktop, cancellationToken);

        // Assert
        var members = window.Comparison.Table.Columns;
        using (Assert.Multiple())
        {
            await Assert.That(members).All(member => member.Values.IsDifferent);
            await Assert.That(members[0].Declaration.DeclaringType).IsEqualTo("Autodesk.Revit.DB.Element");
            await Assert.That(members.Select(member => member.Name)).DoesNotContain("Name").Because("the first column contains the names of the objects");
            await Assert.That(window.ObjectTable.Columns.OfType<MemberColumn>().Select(column => column.Member)).IsEquivalentTo(members);
        }
    }

    [Test]
    public async Task HasCommonValues_SelectedInFilter_AddsColumns(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);

        // Act
        window.Inspector.Comparison.HasCommonValues = true;
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(window.Comparison.Table.Columns).Contains(member => member is { Name: "IsStackedWall", Values.IsDifferent: false });
        await Assert.That(window.Inspector.IsFilterChanged).IsTrue();
    }

    [Test]
    public async Task HasCommonValues_FilterOpensInEachLayout_PreservesChoice(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(2)]);
        window.Resize(width: 1400, height: 900);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);
        var button = window.FindVisible<Button>().Single(static button => button.Flyout is Flyout { Content: MemberFilterView });

        // Act
        window.Click(button);
        var indexInList = FindValues().SelectedIndex;
        button.Flyout!.Hide();
        ConnectedDesktop.RunJobs();
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        window.Inspector.Comparison.HasCommonValues = false;
        ConnectedDesktop.RunJobs();
        window.Click(button);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(indexInList).IsEqualTo(0);
            await Assert.That(FindValues().SelectedIndex).IsEqualTo(1);
            await Assert.That(FindValues().FindVisible<SegmentedItem>().Select(static segment => segment.IsSelected)).IsEquivalentTo([false, true], CollectionOrdering.Matching);
            await Assert.That(window.Inspector.Comparison.HasCommonValues).IsFalse();
        }

        Segmented FindValues()
        {
            return ((MemberFilterView)((Flyout)button.Flyout!).Content!).FindVisible<Segmented>().Single(static segmented => AutomationProperties.GetName(segmented) is "Values");
        }
    }

    [Test]
    public async Task Click_TableAndAllValues_ShowsColumnsWithCommonValues(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(2)]);
        window.Resize(width: 1400, height: 900);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);

        // Act
        window.Click(window.FindVisible<SegmentedItem>().Single(static segment => AutomationProperties.GetName(segment) is "Table"));
        window.Click(window.FindVisible<Button>().Single(static button => button.Flyout is Flyout { Content: MemberFilterView }));
        window.Click(window.FindVisible<MemberFilterView>().Single().FindVisible<SegmentedItem>().Single(static segment => segment.Content is "All"));

        // Assert
        await Assert.That(window.Inspector.Comparison.Layout).IsEqualTo(ComparisonLayout.Table);
        await Assert.That(window.ObjectTable.Columns.OfType<MemberColumn>().Select(static column => column.Member)).Contains(static member => member is { Name: "IsStackedWall", Values.IsDifferent: false });
    }

    [Test]
    public async Task ClickMenu_HideColumnAndShowAll_ChangesColumnsOfNextSet(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);

        // Act
        await window.OpenMenuAsync(window.ShowColumn("Orientation"), cancellationToken);
        window.ClickMenu("Hide Column");
        desktop.Addin.Selection.Select([.. desktop.Walls.Skip(ObjectCount).Take(5)]);
        await window.WaitForSetAsync(objectCount: 5, cancellationToken);
        var isVisibleInNextSet = HasColumn(window, "Orientation");
        await window.OpenMenuAsync(window.ShowColumn("Width"), cancellationToken);
        window.ClickMenu("Show All Columns");
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(isVisibleInNextSet).IsFalse();
        await Assert.That(HasColumn(window, "Orientation")).IsTrue();
    }

    [Test]
    public async Task Open_SmallerSetWithPointerOverLastColumn_ShowsNextSet(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);
        var columnCount = window.ObjectTable.Columns.Count;
        window.MoveToLastColumn();

        // Act
        desktop.Addin.Selection.Select([.. desktop.Walls.Skip(ObjectCount).Take(2)]);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.ObjectTable.Columns.Count).IsLessThan(columnCount);
            await AssertTableAsync(window);
        }
    }

    [Test]
    public async Task HasCommonValues_SelectedInSetAfterSingleObject_AddsColumns(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);
        desktop.Addin.Selection.Select([desktop.Walls[0]]);
        await window.WaitForMembersAsync(cancellationToken);
        desktop.Addin.Selection.Select([.. desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Casework").Take(2)]);
        await window.WaitForSetAsync(objectCount: 2, cancellationToken);

        // Act
        window.Inspector.Comparison.HasCommonValues = true;
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(window.Comparison.Table.Columns).Contains(static member => !member.Values.IsDifferent);
        await AssertTableAsync(window);
    }

    [Test]
    public async Task HasCommonValues_ClearedWithPointerOverRemovedColumn_PreservesRows(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);
        window.Inspector.Comparison.HasCommonValues = true;
        ConnectedDesktop.RunJobs();
        window.ObjectTable.ScrollIntoView(window.Comparison.Rows[^1], column: null);
        ConnectedDesktop.RunJobs();
        window.MoveToLastColumn();
        window.Click(window.GetCells("Mark")[1]);
        window.MoveToLastColumn();
        var offset = window.ObjectTable.VerticalOffset;
        var selectedRow = window.Comparison.SelectedRow;

        // Act
        window.Inspector.Comparison.HasCommonValues = false;
        ConnectedDesktop.RunJobs();
        var cells = window.GetCells(window.Comparison.Table.Columns[^1].Name);
        window.MouseMove(window.GetBounds(cells[^2]).Center);
        ConnectedDesktop.RunJobs();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(offset).IsGreaterThan(0);
            await Assert.That(window.ObjectTable.VerticalOffset).IsEqualTo(offset);
            await Assert.That(window.ObjectTable.IsKeyboardFocusWithin).IsTrue();
            await Assert.That(selectedRow).IsNotNull();
            await Assert.That(window.Comparison.SelectedRow).IsEqualTo(selectedRow);
            await Assert.That(window.ObjectTable.SelectedItem).IsEqualTo(selectedRow);
            await AssertTableAsync(window);
        }
    }

    [Test]
    public async Task DragHeader_ToFirstPosition_MovesColumnOfStep(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);
        var names = window.Comparison.Table.Columns.Select(member => member.Name).ToArray();
        var start = window.GetBounds(window.ShowColumn(names[2])).Position + new Point(20, 8);
        var end = window.GetBounds(window.ShowColumn(names[0])).Position + new Point(4, 8);

        // Act
        window.MouseMove(start);
        window.MouseDown(start, MouseButton.Left);
        for (var part = 1; part <= 10; part++)
        {
            window.MouseMove(start + (end - start) * (part / 10d), RawInputModifiers.LeftMouseButton);
        }

        window.MouseUp(end, MouseButton.Left);
        ConnectedDesktop.RunJobs();

        // Assert
        await Assert.That(window.Comparison.Table.Columns.Take(3).Select(member => member.Name)).IsEquivalentTo([names[2], names[0], names[1]], CollectionOrdering.Matching);
        await Assert.That(window.Comparison.Table.Order).IsNull().Because("a move doesn't sort the objects");
    }

    [Test]
    public async Task Click_BarOfHeader_OpensObjectsWithoutSorting(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);
        var step = window.Comparison;
        var chart = window.ShowColumn("Flipped").FindVisible<DistributionChart>().Single();

        // Act
        window.Click(chart, horizontalPart: 0.1, verticalPart: 0.8);
        await window.WaitAsync(() => window.Inspector.CurrentStep != step, cancellationToken);

        // Assert
        await Assert.That(window.Comparison.Target.Name).StartsWith("Flipped: ");
        await Assert.That(window.Comparison.Comparison.ObjectCount).IsLessThan(ObjectCount);
        await Assert.That(step.Table.Order).IsNull();
    }

    [Test]
    [Arguments(true)]
    [Arguments(false)]
    public async Task Open_CellByKeyOrDoubleClick_OpensValueAfterObject(bool isKey, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);
        window.ShowColumn("WallType");

        // Act
        window.ClickOutsideLink(window.GetCells("WallType")[1]);

        if (isKey)
        {
            window.Press(PhysicalKey.Enter);
        }
        else
        {
            window.ClickOutsideLink(window.GetCells("WallType")[1]);
        }

        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Path.Select(step => step.Target.Name)).IsEquivalentTo([$"{ObjectCount} objects", $"Wall {desktop.Walls[1].Id}", "WallType"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Press_EnterInCellWithNumber_OpensObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);
        window.ShowColumn("Width");

        // Act
        window.ClickOutsideLink(window.GetCells("Width")[1]);
        window.Press(PhysicalKey.Enter);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Path.Select(step => step.Target.Name)).IsEquivalentTo([$"{ObjectCount} objects", $"Wall {desktop.Walls[1].Id}"], CollectionOrdering.Matching);
    }

    [Test]
    public async Task Press_ShiftEnterInCellWithObject_OpensValueInNewWindow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);
        window.ShowColumn("WallType");
        window.ClickOutsideLink(window.GetCells("WallType")[1]);

        // Act
        window.Press(PhysicalKey.Enter, RawInputModifiers.Shift);
        await window.WaitAsync(() => desktop.Windows.Count == 2, cancellationToken);
        await desktop.Windows[1].WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Path).HasSingleItem();
        await Assert.That(desktop.Windows[1].OpenedObject!.Type).IsEqualTo("Autodesk.Revit.DB.WallType");
    }

    [Test]
    [Arguments(true, "Autodesk.Revit.DB.WallType")]
    [Arguments(false, "Autodesk.Revit.DB.Wall")]
    public async Task Click_LinkWithControl_OpensNewWindow(bool isValue, string expectedType, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);
        window.ShowColumn("WallType");
        var cell = window.GetCells("WallType")[1];
        var link = isValue ? cell.FindVisible<Button>().First() : cell.FindAncestorOfType<DataGridRow>()!.FindVisible<Button>().First(static button => button.DataContext is ItemRow);

        // Act
        window.Click(link, RawInputModifiers.Control);
        await window.WaitAsync(() => desktop.Windows.Count == 2, cancellationToken);
        await desktop.Windows[1].WaitForMembersAsync(cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Path).HasSingleItem();
        await Assert.That(desktop.Windows[1].OpenedObject!.Type).IsEqualTo(expectedType);
    }

    [Test]
    public async Task Press_F6AndF7OnRow_SelectsAndShowsObjectInRevit(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);
        window.ShowColumn("Length");
        window.Click(window.GetCells("Length")[1]);

        // Act
        window.Press(PhysicalKey.F6);
        await window.Inspector.SelectInRevitCommand.ExecutionTask!.WaitAsync(cancellationToken);
        window.Press(PhysicalKey.F7);
        await window.Inspector.ShowInRevitCommand.ExecutionTask!.WaitAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(desktop.Addin.Selection.SelectedElements).IsEquivalentTo([desktop.Walls[1]]);
            await Assert.That(desktop.Requests!.Count("selection/select")).IsEqualTo(1);
            await Assert.That(desktop.Requests.Count("selection/show")).IsEqualTo(1);
        }
    }

    [Test]
    public async Task ClickMenu_KeepOnlyThisValue_OpensObjectsWithValue(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);
        window.ShowColumn("Orientation");
        var cell = window.GetCells("Orientation")[2];
        var value = cell.Value!;

        // Act
        await window.OpenMenuAsync(cell, cancellationToken);
        window.ClickMenu("Keep Only This Value");
        await window.WaitForSetAsync(value.ObjectCount, cancellationToken);

        // Assert
        await Assert.That(window.Inspector.Path).Count().IsEqualTo(2);
        await Assert.That(window.Comparison.Comparison.Members.Single(member => member.Declaration.Name == "Orientation").Frequencies.Select(frequency => frequency.Text!)).IsEquivalentTo([value.Text!]);
    }

    [Test]
    public async Task ClickMenu_KeepOnlyThisValueDuringSecondRefresh_OpensObjectsWithPreviousValue(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider, isDirect: true);
        var window = await OpenTableAsync(desktop, cancellationToken);
        window.Resize(width: 1400, height: 500);
        window.ShowColumn("Orientation");
        var member = window.Comparison.Table.Columns.Single(static member => member.Name == "Orientation");
        var texts = window.Comparison.Objects.Select(row => window.Comparison.ComparedObjects.FindValue(row, member)!.Text!).ToArray();
        DirectRequests.Current!.Duration = TimeSpan.FromMilliseconds(200);

        // Act
        await RefreshAsync();
        await RefreshAsync();
        window.MouseWheel(window.GetBounds(window.ObjectTable).Center, new Vector(0, -20));
        ConnectedDesktop.RunJobs();
        DirectRequests.Current.Duration = TimeSpan.Zero;
        var cell = window.GetCells("Orientation").First(static cell => cell.DataContext is ItemRow { IsUnread: true });
        var rowIndex = ((ItemRow)cell.DataContext!).Index;
        var value = cell.Value;
        await window.OpenMenuAsync(cell, cancellationToken);
        window.ClickMenu("Keep Only This Value");
        await window.WaitAsync(() =>
        {
            timeProvider.Advance(TimeSpan.FromMilliseconds(100));

            return window is { IsReplacing: false, Inspector.Path.Count: 2 } && window.Comparison.Comparison.ReadCount == texts.Count(text => text == texts[rowIndex]);
        }, cancellationToken);

        // Assert
        await Assert.That(value?.Text).IsEqualTo(texts[rowIndex]);
        await Assert.That(window.Comparison.Comparison.Members.Single(static member => member.Declaration.Name == "Orientation").Frequencies.Select(static frequency => frequency.Text!)).IsEquivalentTo([texts[rowIndex]]);

        return;

        async Task RefreshAsync()
        {
            var comparison = window.Comparison.Comparison;
            window.Press(PhysicalKey.F5);
            await window.WaitAsync(() =>
            {
                timeProvider.Advance(TimeSpan.FromMilliseconds(100));

                return window.Comparison.Comparison != comparison;
            }, cancellationToken);
        }
    }

    [Test]
    public async Task ClickMenu_CompareSelectedObjects_OpensThem(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);
        window.ShowColumn("Orientation");
        var cells = window.GetCells("Orientation");
        window.Click(cells[1]);
        window.Click(cells[3], RawInputModifiers.Shift);

        // Act
        await window.OpenMenuAsync(cells[2], cancellationToken);
        window.ClickMenu("Compare 3 Objects");
        await window.WaitForSetAsync(objectCount: 3, cancellationToken);

        // Assert
        await Assert.That(window.Comparison.Objects.Select(row => row.Item!.Element!.ElementId)).IsEquivalentTo(desktop.Walls.Skip(1).Take(3).Select(wall => wall.Id));
    }

    [Test]
    public async Task Back_FromValueToScrolledTable_RestoresScrollPosition(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);
        window.ObjectTable.ScrollIntoView(window.Comparison.Rows[^1], column: null);
        ConnectedDesktop.RunJobs();
        var offset = window.ObjectTable.VerticalOffset;
        var member = window.Comparison.Table.Columns.First(static column => column.Segments is [{ Values.ObjectCount: > 1 }, ..]);

        // Act
        member.Filter(member.Segments[0].Values);
        await window.WaitForSetAsync(member.Segments[0].Values.ObjectCount, cancellationToken);
        var subsetOffset = window.ObjectTable.VerticalOffset;
        window.Press(PhysicalKey.Backspace);
        await window.WaitForSetAsync(ObjectCount, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(offset).IsGreaterThan(0);
            await Assert.That(subsetOffset).IsEqualTo(0);
            await Assert.That(window.ObjectTable.VerticalOffset).IsEqualTo(offset);
        }
    }

    [Test]
    public async Task Search_ElementId_ShowsObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenTableAsync(desktop, cancellationToken);

        // Act
        window.Comparison.SearchText = $"{desktop.Walls[7].Id}";
        await window.WaitAsync(() => window.Comparison.Objects.Count < ObjectCount, cancellationToken);

        // Assert
        await Assert.That(window.Comparison.Objects.Select(row => row.Item!.Element!.ElementId)).IsEquivalentTo([desktop.Walls[7].Id]);
    }

    [Test]
    public async Task Open_UnreadObjects_ShowsSkeletonsUntilResponse(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider, isDirect: true);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Resize(width: 1400, height: 900);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        await desktop.WaitForNextObjectAsync(window, timeProvider, cancellationToken);
        DirectRequests.Current!.Duration = TimeSpan.FromMilliseconds(200);

        // Act
        desktop.Addin.Selection.Select([.. desktop.Walls.Take(ObjectCount)]);
        await window.WaitAsync(() =>
        {
            timeProvider.Advance(TimeSpan.FromMilliseconds(100));

            return window.Inspector.CurrentStep is ComparisonStep { Comparison.ReadCount: > 0, Table.Columns.Count: > 0 };
        }, cancellationToken);

        ConnectedDesktop.RunJobs();
        var skeletonCount = window.ObjectTable.FindVisible<Skeleton>().Count();
        DirectRequests.Current.Duration = TimeSpan.FromMilliseconds(1);
        while (window.Comparison.IsReading)
        {
            timeProvider.Advance(TimeSpan.FromMilliseconds(100));
            ConnectedDesktop.RunJobs();
        }

        // Assert
        await Assert.That(skeletonCount).IsGreaterThan(0);
        await Assert.That(window.ObjectTable.FindVisible<Skeleton>()).IsEmpty();
    }

    private static async Task AssertTableAsync(LookupWindow window)
    {
        await Assert.That(window.FindVisible<ObjectTableView>().Single().DataContext).IsEqualTo(window.Comparison);
        await Assert.That(window.ObjectTable.Columns.OfType<MemberColumn>().Select(column => column.Member)).IsEquivalentTo(window.Comparison.Table.Columns);
        await Assert.That(window.ObjectTable.FindVisible<DataGridRow>()).IsNotEmpty().And.All(row => row.DataContext == window.Comparison.Objects[row.Index]);
    }

    private static bool HasColumn(LookupWindow window, string name)
    {
        return window.ObjectTable.Columns.OfType<MemberColumn>().Any(column => column.Member.Name == name);
    }

    private static async Task<LookupWindow> OpenTableAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(ObjectCount)]);
        window.Resize(width: 1400, height: 900);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        await window.WaitForSetAsync(ObjectCount, cancellationToken);

        return window;
    }
}
