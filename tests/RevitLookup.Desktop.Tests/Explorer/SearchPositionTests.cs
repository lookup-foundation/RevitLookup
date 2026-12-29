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
using Avalonia.Input;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Tests.Menus;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Editing;
using RevitLookup.Playground.Revit.Sessions;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Explorer;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class SearchPositionTests
{
    /// <summary>
    ///     The place of a row in the category Materials that is far below the visible rows.
    /// </summary>
    private const int DistantIndex = 80;

    [Test]
    public async Task Search_ScrolledTree_ShowsFirstRowsOfEachResult(CancellationToken cancellationToken)
    {
        // Arrange
        var timeProvider = new FakeTimeProvider();
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: timeProvider);
        var window = await OpenScrolledTreeAsync(desktop, cancellationToken);
        var root = window.Explorer.Tree.Root;
        var treeRows = window.FindRows();

        // Act
        window.Explorer.SearchText = "Gla";
        ConnectedDesktop.Settle();
        var rowsBeforeResult = window.FindRows();
        await FinishSearchAsync(window, timeProvider, cancellationToken);
        var firstRow = window.FindRows()[0];
        var isFirstRow = firstRow == root.Children[0];
        GetScroll(window).Offset = new Vector(0, 2_000);
        ConnectedDesktop.Settle();
        var resultRows = window.FindRows();
        window.Explorer.SearchText = "Glazed";
        ConnectedDesktop.Settle();
        var rowsBeforeNextResult = window.FindRows();
        await FinishSearchAsync(window, timeProvider, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rowsBeforeResult).IsEquivalentTo(treeRows, CollectionOrdering.Matching);
            await Assert.That(isFirstRow).IsTrue();
            await Assert.That(rowsBeforeNextResult).IsEquivalentTo(resultRows, CollectionOrdering.Matching);
            await Assert.That(window.FindRows()[0]).IsEqualTo(root.Children[0]);
        }
    }

    [Test]
    [Arguments("Glazed")]
    [Arguments("Unknown name")]
    public async Task CloseSearch_SameObjects_ReturnsToRowsBeforeSearch(string text, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenScrolledTreeAsync(desktop, cancellationToken);
        var rows = window.FindRows();
        var selectedRows = window.Explorer.Tree.SelectedRows;
        var offset = GetScroll(window).Offset;

        // Act
        await window.SearchAsync(text, cancellationToken);
        window.Press(PhysicalKey.Escape);
        await window.Explorer.LoadCommand.ExecutionTask!.WaitAsync(cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetScroll(window).Offset).IsEqualTo(offset);
            await Assert.That(window.FindRows()).IsEquivalentTo(rows, CollectionOrdering.Matching);
            await Assert.That(window.Explorer.Tree.SelectedRows).IsEquivalentTo(selectedRows);
        }
    }

    [Test]
    [Arguments("Glazed")]
    [Arguments("Unknown name")]
    [Arguments("")]
    public async Task PressEscape_SelectedRowAboveVisibleRows_MovesFocusToTreeAtSamePosition(string text, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenScrolledTreeAsync(desktop, cancellationToken);
        var selectedRow = window.Explorer.Tree.SelectedRows.Single();
        var nextRow = selectedRow.Parent!.Children[Array.IndexOf(selectedRow.Parent.Children, selectedRow) + 1];
        var offset = GetScroll(window).Offset;
        await window.SearchAsync(text, cancellationToken);

        // Act
        window.Press(PhysicalKey.Escape);
        await window.Explorer.LoadCommand.ExecutionTask!.WaitAsync(cancellationToken);
        ConnectedDesktop.Settle();
        var isTreeFocused = window.FindVisible<TreeDataGrid>().Single().IsKeyboardFocusWithin;
        var offsetAfterSearch = GetScroll(window).Offset;
        window.Press(PhysicalKey.ArrowDown);
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(isTreeFocused).IsTrue();
            await Assert.That(offsetAfterSearch).IsEqualTo(offset);
            await Assert.That(window.Explorer.Tree.SelectedRows).IsEquivalentTo([nextRow]);
            await Assert.That(window.FindRows()).Contains(nextRow);
            await Assert.That(window.FocusManager!.GetFocusedElement()).IsAssignableTo<TreeDataGridCell>();
        }
    }

    [Test]
    public async Task PressContextMenu_SelectedRowAboveVisibleRows_OpensItsMenu(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenScrolledTreeAsync(desktop, cancellationToken);
        await window.SearchAsync("Glazed", cancellationToken);
        window.Press(PhysicalKey.Escape);
        await window.Explorer.LoadCommand.ExecutionTask!.WaitAsync(cancellationToken);
        ConnectedDesktop.Settle();

        // Act
        window.Press(PhysicalKey.ContextMenu);
        await window.WaitForMenuAsync(cancellationToken);

        // Assert
        await Assert.That(window.MenuTexts).Contains("Open in New Window (Shift+Enter)").And.Contains("Select in Revit (F6)");
    }

    [Test]
    [Arguments("Glazed")]
    [Arguments("")]
    public async Task PressEscape_PartOfSelectedRowIsVisible_PreservesPosition(string text, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenScrolledTreeAsync(desktop, cancellationToken);
        await window.SelectAsync(window.FindRows()[3], cancellationToken);
        var row = window.FindVisible<TreeDataGridRow>().Single(row => row.Model == window.Explorer.Tree.SelectedRows.Single());
        GetScroll(window).Offset = new Vector(0, row.Bounds.Center.Y);
        ConnectedDesktop.Settle();
        var offset = GetScroll(window).Offset;
        await window.SearchAsync(text, cancellationToken);

        // Act
        window.Press(PhysicalKey.Escape);
        await window.Explorer.LoadCommand.ExecutionTask!.WaitAsync(cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(GetScroll(window).Offset).IsEqualTo(offset);
            await Assert.That(window.FindVisible<TreeDataGrid>().Single().IsKeyboardFocusWithin).IsTrue();
        }
    }

    [Test]
    public async Task CloseSearch_OpenedMatch_ShowsItsRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenScrolledTreeAsync(desktop, cancellationToken);
        await window.SearchAsync("Glazed", cancellationToken);
        await window.SelectAsync(window.FindRows()[0], cancellationToken);

        // Act
        window.Press(PhysicalKey.Escape);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        await Assert.That(window.FindRows()).Contains(window.Explorer.Tree.SelectedRows.Single());
    }

    [Test]
    public async Task CloseSearch_ElementDeletedDuringSearch_RemovesItsRow(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenScrolledTreeAsync(desktop, cancellationToken);
        var branch = window.Explorer.Tree.SelectedRows.Single().Parent!;
        var count = branch.Children.Length;
        var element = desktop.FindElement(window.FindRows()[^1]);
        await window.SearchAsync("Glazed", cancellationToken);
        desktop.Addin.Revit.Commit(() => new ModelTransaction { Name = "Delete", DeletedElements = element.Document.Delete([element]) });
        window.Press(PhysicalKey.F5);

        // Act
        window.Explorer.CloseSearchCommand.Execute(null);
        await window.WaitAsync(() => branch.Children.Length == count - 1, cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(window.FindRows().Select(static row => row.Description)).DoesNotContain(element.Description);
    }

    [Test]
    public async Task CloseSearch_DeletionUndoneDuringSearch_SelectsRowAtPreviousPosition(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenScrolledTreeAsync(desktop, cancellationToken);
        var element = desktop.FindElement(window.Explorer.Tree.SelectedRows.Single());
        EmulatedEditing.Delete(desktop.Addin.Revit, [element]);
        window.Explorer.RefreshCommand.Execute(null);
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows.Count == 0, cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var offset = GetScroll(window).Offset;
        await window.SearchAsync("Glazed", cancellationToken);
        desktop.Addin.Revit.Undo();
        window.Explorer.RefreshCommand.Execute(null);

        // Act
        window.Explorer.CloseSearchCommand.Execute(null);
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows.Count == 1, cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        await Assert.That(GetScroll(window).Offset).IsEqualTo(offset);
        await Assert.That(window.Explorer.Tree.SelectedRows.Single().Name).IsEqualTo(element.Name);
    }

    [Test]
    public async Task CloseSearch_OtherGrouping_ShowsRowsOfGrouping(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await OpenScrolledTreeAsync(desktop, cancellationToken);
        await window.SearchAsync("Glazed", cancellationToken);

        // Act
        window.Explorer.Grouping = TreeGrouping.Class;
        window.Explorer.CloseSearchCommand.Execute(null);
        await window.Explorer.LoadCommand.ExecutionTask!.WaitAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Explorer.Tree.SelectedRows.Single().Parent!.Name).IsEqualTo("Material");
            await Assert.That(window.FindRows()).Contains(window.Explorer.Tree.SelectedRows.Single());
        }
    }

    /// <summary>
    ///     Opens a window with a material and scrolls the tree to another one.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the window, whose selected row is above the visible ones.
    /// </returns>
    private static async Task<MainWindow> OpenScrolledTreeAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.Revit.Session.Document!.GetElements("Materials")[0]);
        await window.WaitForObjectAsync(cancellationToken);

        var tree = window.Explorer.Tree;
        var row = tree.SelectedRows.Single().Parent!.Children[DistantIndex];
        window.FindVisible<TreeDataGrid>().Single().RowsPresenter!.BringIntoView(tree.Reveal([row]));
        await window.WaitForRowsAsync(cancellationToken);

        return window;
    }

    private static async Task FinishSearchAsync(MainWindow window, FakeTimeProvider timeProvider, CancellationToken cancellationToken)
    {
        timeProvider.Advance(ExplorerViewModel.SearchDelay);
        await window.Explorer.LoadCommand.ExecutionTask!.WaitAsync(cancellationToken);
        ConnectedDesktop.Settle();
    }

    private static ScrollViewer GetScroll(MainWindow window)
    {
        return (ScrollViewer)window.FindVisible<TreeDataGrid>().Single().Scroll!;
    }
}
