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
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Controls;
using LookupFoundation.UI.Avalonia.Inspection;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Editing;
using RevitLookup.Playground.Revit.Model.Elements;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ComparisonFailureTests
{
    private const int ObjectCount = 4;

    [Test]
    public async Task Refresh_DeletedObject_ShowsDeletedRowUntilUndo(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSetAsync(desktop, ComparisonLayout.Table, cancellationToken);
        ModelCommands.Delete(desktop.Addin.Revit, [desktop.Walls[1]]);

        // Act
        window.Press(PhysicalKey.F5);
        await window.WaitForSetAsync(ObjectCount - 1, cancellationToken);
        var deletedRows = window.Comparison.Rows.OfType<ItemRow>().Select(static row => row.Failure == InspectorFailure.ObjectDeleted).ToArray();
        desktop.Addin.Revit.Undo();
        window.Explorer.RefreshCommand.Execute(null);
        await window.WaitForSetAsync(ObjectCount, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(deletedRows).IsEquivalentTo([false, true, false, false], CollectionOrdering.Matching);
            await Assert.That(window.Comparison.UnreadableCount).IsEqualTo(0);
            await Assert.That(window.FindVisible<EmptyState>()).IsEmpty();
        }
    }

    [Test]
    [Arguments(ComparisonLayout.List)]
    [Arguments(ComparisonLayout.Table)]
    [Arguments(ComparisonLayout.Charts)]
    public async Task Refresh_DeletedSet_ShowsMessageUntilUndo(ComparisonLayout layout, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSetAsync(desktop, layout, cancellationToken);
        ModelCommands.Delete(desktop.Addin.Revit, [.. desktop.Walls.Take(ObjectCount)]);

        // Act
        window.Press(PhysicalKey.F5);
        var message = await WaitForMessageAsync(window, cancellationToken);
        desktop.Addin.Revit.Undo();
        window.Explorer.RefreshCommand.Execute(null);
        await window.WaitAsync(() => window.Comparison.Failure is null, cancellationToken);
        await window.WaitForSetAsync(ObjectCount, cancellationToken);

        // Assert
        await Assert.That(message).IsEqualTo(("The objects are deleted", "Try Again"));
        await Assert.That(window.FindVisible<EmptyState>()).IsEmpty();
    }

    [Test]
    public async Task Refresh_DeletedSetWithLongDetails_HidesScrollBarOfDetails(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSetAsync(desktop, ComparisonLayout.List, cancellationToken);
        window.Resize(width: 1400, height: 500);
        await window.WaitAsync(() => FindScrollBars().Any(), cancellationToken);
        ModelCommands.Delete(desktop.Addin.Revit, [.. desktop.Walls.Take(ObjectCount)]);

        // Act
        window.Press(PhysicalKey.F5);
        await WaitForMessageAsync(window, cancellationToken);

        // Assert
        await Assert.That(FindScrollBars()).IsEmpty();

        return;

        IEnumerable<ScrollBar> FindScrollBars() => window.FindVisible<DetailsView>().Single().FindVisible<ScrollBar>();
    }

    [Test]
    [Arguments(ComparisonLayout.List)]
    [Arguments(ComparisonLayout.Table)]
    [Arguments(ComparisonLayout.Charts)]
    public async Task TryAgain_SetThatRevitCannotRead_ShowsValues(ComparisonLayout layout, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.Addin.Revit.Session.ShouldFailReading = true;
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Inspector.Comparison.Layout = layout;

        // Act
        await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(ObjectCount)]);
        var message = await WaitForMessageAsync(window, cancellationToken);
        var (status, isReading) = (window.Comparison.Status, window.Comparison.IsReading);
        desktop.Addin.Revit.Session.ShouldFailReading = false;
        window.Click(window.FindVisible<EmptyState>().Single().FindVisible<Button>().Single());
        await window.WaitForSetAsync(ObjectCount, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(message).IsEqualTo(("The reading of the object failed", "Try Again"));
            await Assert.That(status).IsEmpty();
            await Assert.That(isReading).IsFalse();
            await Assert.That(window.FindVisible<EmptyState>()).IsEmpty();
        }
    }

    [Test]
    [Arguments(ComparisonLayout.List)]
    [Arguments(ComparisonLayout.Table)]
    [Arguments(ComparisonLayout.Charts)]
    public async Task Open_SetWithUnreadableObject_ShowsValuesOfOtherObjects(ComparisonLayout layout, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        desktop.Addin.Revit.Session.UnreadableElements = [desktop.Walls[1]];

        // Act
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Inspector.Comparison.Layout = layout;
        await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(ObjectCount)]);
        await window.WaitForSetAsync(ObjectCount - 1, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Comparison.Failure).IsNull();
            await Assert.That(window.Comparison.Status).IsEqualTo($"1 of {ObjectCount} objects not read");
            await Assert.That(window.FindVisible<EmptyState>()).IsEmpty();
        }
    }

    [Test]
    public async Task Refresh_UnreadableObject_ShowsExceptionInItsRowUntilNextReading(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSetAsync(desktop, ComparisonLayout.Table, cancellationToken);
        var names = window.Comparison.Objects.Select(static row => row.Name).ToArray();
        desktop.Addin.Revit.Session.UnreadableElements = [desktop.Walls[1]];

        // Act
        window.Press(PhysicalKey.F5);
        await window.WaitForSetAsync(ObjectCount - 1, cancellationToken);
        var namesWithException = window.Comparison.Objects.Select(static row => row.Name).ToArray();
        var exceptions = window.ObjectTable.FindVisible<DataGridRow>().OrderBy(static row => row.Index).Select(FindException).ToArray();
        desktop.Addin.Revit.Session.UnreadableElements = [];
        window.Press(PhysicalKey.F5);
        await window.WaitForSetAsync(ObjectCount, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(namesWithException).IsEquivalentTo(names, CollectionOrdering.Matching);
            await Assert.That(exceptions).IsEquivalentTo([null, "InternalException: A managed exception was thrown by Revit or by one of its external applications.", null, null], CollectionOrdering.Matching);
            await Assert.That(window.ObjectTable.FindVisible<DataGridRow>().Select(FindException)).All(static exception => exception is null);
        }
    }

    [Test]
    public async Task Refresh_DeletedAndUnreadableObjects_ShowsException(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSetAsync(desktop, ComparisonLayout.Table, cancellationToken);
        ModelCommands.Delete(desktop.Addin.Revit, [desktop.Walls[0]]);
        desktop.Addin.Revit.Session.ShouldFailReading = true;

        // Act
        window.Press(PhysicalKey.F5);
        var message = await WaitForMessageAsync(window, cancellationToken);

        // Assert
        await Assert.That(message).IsEqualTo(("The reading of the object failed", "Try Again"));
    }

    [Test]
    public async Task Open_CollectionWithUnreadableObject_ShowsExceptionInItsRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var stackedWall = desktop.Walls.OfType<SampleWall>().First(static wall => wall.StackedMembers.Count > 1);
        desktop.Addin.Revit.Session.UnreadableElements = [stackedWall.StackedMembers[0]];
        var window = await desktop.RequestWindowAsync(cancellationToken, stackedWall);
        window.Inspector.Comparison.Layout = ComparisonLayout.List;
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        window.GetMember("GetStackedWallMemberIds()").OpenCommand.Execute(null);
        await window.WaitAsync(() => window.Inspector.CurrentStep is ItemsStep { Rows.Count: > 1 } step && step.Rows.All(static row => !row.IsUnread), cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        var rows = window.Inspector.CurrentStep!.Rows.OfType<ItemRow>().ToArray();

        using (Assert.Multiple())
        {
            await Assert.That(rows.Select(static row => row.Failure?.Error?.Type)).IsEquivalentTo(["InternalException", null], CollectionOrdering.Matching);
            await Assert.That(rows.Select(static row => row.CanOpen)).IsEquivalentTo([false, true], CollectionOrdering.Matching);
            await Assert.That(window.FindVisible<RowListView>().Single().FindVisible<Badge>().Select(static badge => badge.Content)).IsEquivalentTo(new object?[] { "InternalException" });
        }
    }

    [Test]
    [Arguments(ComparisonLayout.List)]
    [Arguments(ComparisonLayout.Table)]
    [Arguments(ComparisonLayout.Charts)]
    public async Task Press_EscapeBeforeFirstResponse_ShowsMessage(ComparisonLayout layout, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Inspector.Comparison.Layout = layout;
        desktop.AfterNextObjects(() => desktop.Addin.Revit.IsDialogOpen = true);
        await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(ObjectCount)]);
        await desktop.ReportWaitAsync(cancellationToken);
        await window.WaitAsync(() => window.Inspector is { IsWaiting: true, CurrentStep: ComparisonStep }, cancellationToken);

        // Act
        window.Press(PhysicalKey.Escape);
        var message = await WaitForMessageAsync(window, cancellationToken);
        var status = window.Comparison.Status;
        desktop.Addin.Revit.IsDialogOpen = false;
        window.Press(PhysicalKey.F5);
        await window.WaitForSetAsync(ObjectCount, cancellationToken);

        // Assert
        await Assert.That(message).IsEqualTo(("The reading was canceled", "Try Again"));
        await Assert.That(status).IsEmpty();
    }

    [Test]
    [Arguments(ComparisonLayout.List)]
    [Arguments(ComparisonLayout.Table)]
    [Arguments(ComparisonLayout.Charts)]
    public async Task Press_EscapeDuringRefresh_PreservesValuesAfterDialog(ComparisonLayout layout, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var window = await OpenSetAsync(desktop, layout, cancellationToken);
        var rowCount = window.Comparison.Rows.Count;
        desktop.Addin.Revit.IsDialogOpen = true;
        window.Press(PhysicalKey.F5);
        await desktop.ReportWaitAsync(cancellationToken);
        await window.WaitAsync(() => window.Inspector.IsWaiting, cancellationToken);

        // Act
        window.Press(PhysicalKey.Escape);
        await window.WaitAsync(() => !window.Inspector.IsWaiting, cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = false;
        await desktop.GetService<ObjectReader>().OpenAsync($"{desktop.Walls[0].Id}", documentId: null, cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Comparison.Comparison.ReadCount).IsEqualTo(ObjectCount);
            await Assert.That(window.Comparison.Rows.Count).IsEqualTo(rowCount);
            await Assert.That(window.FindVisible<EmptyState>()).IsEmpty();
        }
    }

    [Test]
    [Arguments(ComparisonLayout.List, "No members found")]
    [Arguments(ComparisonLayout.Table, "No objects found")]
    [Arguments(ComparisonLayout.Charts, "Nothing to show")]
    public async Task ShowAll_SearchWithoutResults_ShowsValues(ComparisonLayout layout, string header, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenSetAsync(desktop, layout, cancellationToken);
        var rowCount = window.Comparison.Rows.Count;

        // Act
        window.Comparison.SearchText = "zzzz";
        var message = await WaitForMessageAsync(window, cancellationToken);
        window.Click(window.FindVisible<EmptyState>().Single().FindVisible<Button>().Single());
        await window.WaitForSetAsync(ObjectCount, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(message).IsEqualTo((header, "Show All"));
            await Assert.That(window.Comparison.SearchText).IsEmpty();
            await Assert.That(window.Comparison.Rows.Count).IsEqualTo(rowCount);
            await Assert.That(window.FindVisible<EmptyState>()).IsEmpty();
        }
    }

    [Test]
    [Arguments(ComparisonLayout.Table, "No items")]
    [Arguments(ComparisonLayout.Charts, "Nothing to show")]
    public async Task Open_EmptyCollection_ShowsMessageWithoutButton(ComparisonLayout layout, string header, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Inspector.Comparison.Layout = layout;
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        await OpenCollectionAsync(desktop, window, "GetStackedWallMemberIds()", cancellationToken);
        var message = await WaitForMessageAsync(window, cancellationToken);

        // Assert
        await Assert.That(message).IsEqualTo((header, null));
    }

    [Test]
    [Arguments(ComparisonLayout.Table)]
    [Arguments(ComparisonLayout.Charts)]
    public async Task Open_CollectionDuringDialog_ShowsMessageOnlyAfterEscape(ComparisonLayout layout, CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        window.Inspector.Comparison.Layout = layout;
        await window.WaitForMembersAsync(cancellationToken);

        // Act
        await OpenCollectionAsync(desktop, window, "GetValidWrappingLocationIndices()", cancellationToken, () => desktop.Addin.Revit.IsDialogOpen = true);
        await desktop.ReportWaitAsync(cancellationToken);
        await window.WaitAsync(() => window.Inspector.IsWaiting, cancellationToken);
        timeProvider.Advance(InspectorViewModel.ReplacementDelay);
        ConnectedDesktop.Settle();
        timeProvider.Advance(InspectorViewModel.ReplacementDelay);
        ConnectedDesktop.Settle();
        var hasMessageDuringDialog = window.FindVisible<EmptyState>().Any();
        window.Press(PhysicalKey.Escape);
        var message = await WaitForMessageAsync(window, cancellationToken);

        // Assert
        await Assert.That(hasMessageDuringDialog).IsFalse().Because("the number of the items is unknown");
        await Assert.That(message).IsEqualTo(("The reading was canceled", "Try Again"));
    }

    [Test]
    public async Task Scroll_RefreshOfTableDuringDialog_ShowsPreviousValuesAndTime(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await OpenSetAsync(desktop, ComparisonLayout.Table, cancellationToken, objectCount: 40);
        window.Resize(width: 1400, height: 500);
        var texts = GetVisibleTexts();
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        window.Press(PhysicalKey.F5);
        await desktop.ReportWaitAsync(cancellationToken);
        await window.WaitAsync(() => window.Inspector.IsWaiting, cancellationToken);
        timeProvider.Advance(TimeSpan.FromSeconds(5));
        await window.WaitAsync(() => window.FindVisible<InfoBar>().Single().Message!.EndsWith("Waiting time: 5 seconds.", StringComparison.Ordinal), cancellationToken);
        var textsDuringDialog = GetVisibleTexts();
        window.MouseWheel(window.GetPlace(window.ObjectTable).Center, new Vector(0, -20));
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(textsDuringDialog).IsNotEmpty().And.All(text => texts.Contains(text));
            await Assert.That(GetVisibleTexts()).IsNotEmpty().And.Contains(text => !texts.Contains(text));
            await Assert.That(window.ObjectTable.FindVisible<Skeleton>()).IsEmpty();
        }

        return;

        string?[] GetVisibleTexts() => window.ObjectTable.FindVisible<DataGridRow>().SelectMany(static row => row.FindVisible<TextBlock>()).Select(static textBlock => textBlock.VisibleText).ToArray();
    }

    /// <summary>
    ///     Finds the type and the message of the exception in the first column of a row.
    /// </summary>
    private static string? FindException(DataGridRow row)
    {
        return row.FindVisible<Badge>().Where(static badge => badge.DataContext is ErrorValue).Select(static badge => $"{badge.Content}: {ToolTip.GetTip(badge)}").SingleOrDefault();
    }

    private static async Task<MainWindow> OpenSetAsync(ConnectedDesktop desktop, ComparisonLayout layout, CancellationToken cancellationToken, int objectCount = ObjectCount)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Inspector.Comparison.Layout = layout;
        await desktop.RequestWindowAsync(cancellationToken, [.. desktop.Walls.Take(objectCount)]);
        await window.WaitForSetAsync(objectCount, cancellationToken);

        return window;
    }

    private static async Task OpenCollectionAsync(ConnectedDesktop desktop, MainWindow window, string member, CancellationToken cancellationToken, Action? prepare = null)
    {
        var collection = await desktop.GetService<ObjectReader>().OpenAsync($"{desktop.Walls[0].Id}.{member}", documentId: null, cancellationToken);
        prepare?.Invoke();
        window.Inspector.OpenPath([new CollectionTarget { ObjectId = collection.ObjectId, Name = collection.Name }]);
    }

    /// <summary>
    ///     Waits for the message in place of the values and returns its header and the text of its button.
    /// </summary>
    private static async Task<(string? Header, string? Button)> WaitForMessageAsync(MainWindow window, CancellationToken cancellationToken)
    {
        await window.WaitAsync(() => window.Inspector.CurrentStep is ComparisonStep && window.FindVisible<EmptyState>().Any(), cancellationToken);
        ConnectedDesktop.Settle();
        var emptyState = window.FindVisible<EmptyState>().Single();

        return (emptyState.Header as string, emptyState.FindVisible<Button>().SingleOrDefault()?.Content as string);
    }
}
