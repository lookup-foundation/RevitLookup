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
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Menus;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Editing;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Explorer;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class StickyRowTests
{
    /// <summary>
    ///     The index of an element that is far below the row of its category.
    /// </summary>
    private const int DistantIndex = 80;

    [Test]
    public async Task Scroll_ElementOfSecondDocument_ShowsItsDocumentAndCategoryAtTop(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (_, window) = await desktop.OpenTwoWindowsAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var document = window.Explorer.Tree.Root.Children[1];
        await window.ExpandAsync(document, cancellationToken);
        var category = document.Children.First(static row => row.Name == "Materials");
        await window.ScrollToAsync(category, cancellationToken);
        await window.ExpandAsync(category, cancellationToken);

        // Act
        await window.ScrollToAsync(category.Children[DistantIndex], cancellationToken);

        // Assert
        await Assert.That(window.FindStickyRows()).IsEquivalentTo([document, category], CollectionOrdering.Matching);
        await Assert.That(window.FindRows()).Contains(category.Children[DistantIndex]).And.All(row => row.Parent == category);
    }

    [Test]
    public async Task Scroll_CommandOfRevit_ShowsApplicationAndBranchAtTop(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        window.Open(Section.Application);
        await window.WaitForRowsAsync(cancellationToken);
        var commands = window.FindRow("Commands");
        await window.ExpandAsync(commands, cancellationToken);

        // Act
        await window.ScrollToAsync(commands.Children[^1], cancellationToken);

        // Assert
        await Assert.That(window.FindStickyRows()).IsEquivalentTo([commands.Parent!, commands], CollectionOrdering.Matching);
        await Assert.That(window.FindRows()).Contains(commands.Children[^1]);
    }

    [Test]
    public async Task Click_StickyDocument_OpensItInItsPlace(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, category) = await OpenScrolledCategoryAsync(desktop, cancellationToken);
        var document = category.Parent!;

        // Act
        window.Click(FindStickyRow(window, document));
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Explorer.Tree.SelectedRows).IsEquivalentTo([document]);
            await Assert.That(window.Explorer.ObjectIds).IsEquivalentTo([document.Content!.ObjectId!]);
            await Assert.That(window.FindStickyRows()).IsEmpty();
            await Assert.That(window.FindTreeRow(document).IsKeyboardFocusWithin).IsTrue();
        }
    }

    [Test]
    public async Task Click_StickyDocumentOfOpenValue_OpensDocument(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, category) = await OpenScrolledCategoryAsync(desktop, cancellationToken);
        var document = category.Parent!;
        await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.Revit.Session.ActiveDocument!);
        await window.WaitForObjectAsync(cancellationToken);
        window.Select("Settings");
        window.Press(PhysicalKey.Enter);
        await window.WaitForObjectAsync(cancellationToken);
        await window.ScrollToAsync(category.Children[DistantIndex], cancellationToken);
        var pathOfValue = window.Inspector.Path;
        var rowsOfValue = window.Explorer.Tree.SelectedRows;

        // Act
        window.Click(FindStickyRow(window, document));
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(pathOfValue).Count().IsEqualTo(2);
            await Assert.That(rowsOfValue).IsEquivalentTo([document]).Because("the row of the document marks its value");
            await Assert.That(window.Inspector.Path).HasSingleItem();
            await Assert.That(window.Explorer.ObjectIds).IsEquivalentTo([document.Content!.ObjectId!]);
        }
    }

    [Test]
    public async Task DoubleClick_StickyCategory_ShowsItInItsPlaceWithItsElements(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, category) = await OpenScrolledCategoryAsync(desktop, cancellationToken);
        var place = window.GetPlace(FindStickyRow(window, category));

        // Act
        window.Click(FindStickyRow(window, category));
        window.Click(window.FindTreeRow(category));
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.FindStickyRows()).IsEquivalentTo([category.Parent!]);
            await Assert.That(window.GetPlace(window.FindTreeRow(category))).IsEqualTo(place);
            await Assert.That(window.FindRows()).Contains(category.Children[0]);
            await Assert.That(window.Explorer.Tree.SelectedRows).IsEquivalentTo([category]);
        }
    }

    [Test]
    [Arguments(0, "Snowdon Towers Sample Architectural")]
    [Arguments(1, "Materials")]
    public async Task RightClick_StickyRow_OpensItsMenuAtSamePosition(int index, string name, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, _) = await OpenScrolledCategoryAsync(desktop, cancellationToken);
        var row = window.FindStickyRows()[index];
        var rows = window.FindRows();

        // Act
        await window.OpenMenuAsync(FindStickyRow(window, row), cancellationToken);
        window.ClickMenu("Copy");
        var text = await window.CopyAsync(() => window.ClickMenu("Object Name"), cancellationToken);
        await window.Explorer.OpenSelectedRowsCommand.ExecutionTask!.WaitAsync(cancellationToken);
        await window.WaitAsync(() => !window.Explorer.IsFindingRows, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(text).IsEqualTo(name);
            await Assert.That(window.Explorer.Tree.SelectedRows).IsEquivalentTo([row]);
            await Assert.That(window.FindRows()).IsEquivalentTo(rows, CollectionOrdering.Matching);
        }
    }

    [Test]
    [Arguments(10)]
    [Arguments(DistantIndex)]
    public async Task Follow_ElementAboveVisibleRows_ShowsItsRowBelowParents(int index, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, category) = await OpenScrolledCategoryAsync(desktop, cancellationToken);
        await window.ScrollToAsync(category.Children[index], cancellationToken);
        var material = desktop.FindElement(category.Children[index]);
        await window.ScrollToAsync(category.Children[^1], cancellationToken);

        // Act
        desktop.Select(material);
        await window.WaitAsync(() => window.SelectedElementIds.SequenceEqual([material.Id]), cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);

        // Assert
        await Assert.That(window.FindStickyRows()).IsEquivalentTo([category.Parent!, category], CollectionOrdering.Matching);
        await Assert.That(window.GetPlace(window.FindTreeRow(category.Children[index])).Y).IsEqualTo(window.GetPlace(FindStickyRow(window, category)).Bottom);
    }

    [Test]
    [Arguments("Glazed")]
    [Arguments("")]
    public async Task PressEscape_SelectedRowUnderParents_PreservesPosition(string text, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, category) = await OpenScrolledCategoryAsync(desktop, cancellationToken);
        var row = category.Children[DistantIndex];
        await ScrollUnderParentsAsync(window, row, cancellationToken);
        var offset = GetScroll(window).Offset;
        var rows = window.FindRows();
        await window.SearchAsync(text, cancellationToken);

        // Act
        window.Press(PhysicalKey.Escape);
        await window.Explorer.LoadCommand.ExecutionTask!.WaitAsync(cancellationToken);
        ConnectedDesktop.Settle();

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(rows).DoesNotContain(row);
            await Assert.That(GetScroll(window).Offset).IsEqualTo(offset);
            await Assert.That(window.FindRows()).IsEquivalentTo(rows, CollectionOrdering.Matching);
            await Assert.That(window.FindVisible<TreeDataGrid>().Single().IsKeyboardFocusWithin).IsTrue();
        }
    }

    [Test]
    public async Task DeleteInRevit_FocusedRowUnderParents_PreservesPosition(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, category) = await OpenScrolledCategoryAsync(desktop, cancellationToken);
        await ScrollUnderParentsAsync(window, category.Children[DistantIndex], cancellationToken);
        var offset = GetScroll(window).Offset;
        var count = category.Children.Length;

        // Act
        ModelCommands.Delete(desktop.Addin.Revit, [desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Materials")[^1]]);
        await window.WaitAsync(() => category.Children.Length == count - 1, cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        await Assert.That(GetScroll(window).Offset).IsEqualTo(offset);
        await Assert.That(window.FindVisible<TreeDataGrid>().Single().IsKeyboardFocusWithin).IsTrue();
    }

    [Test]
    public async Task DeleteInRevit_ElementOfStickyCategory_ShowsNextNumber(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var (window, category) = await OpenScrolledCategoryAsync(desktop, cancellationToken);
        await window.ScrollToAsync(category, cancellationToken);
        await ScrollByWheelAsync(window, stepCount: 20, cancellationToken);
        var count = category.Children.Length;

        // Act
        ModelCommands.Delete(desktop.Addin.Revit, [desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Materials")[^1]]);
        await window.WaitAsync(() => category.Children.Length == count - 1, cancellationToken);

        // Assert
        var texts = FindStickyRow(window, category).FindVisible<TextBlock>().Select(static text => text.Text!);
        await Assert.That(texts).IsEquivalentTo(["Materials", $"{count - 1}"]);
    }

    /// <summary>
    ///     Opens a window and scrolls the tree to a distant material.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the window and the row of the category. The row of the document and the row of the category are at the top of the tree.
    /// </returns>
    private static async Task<(MainWindow Window, ExplorerRow Category)> OpenScrolledCategoryAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
    {
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Materials")[0]);
        await window.WaitForObjectAsync(cancellationToken);
        var category = window.Explorer.Tree.SelectedRows.Single().Parent!;
        await window.ScrollToAsync(category.Children[DistantIndex], cancellationToken);

        return (window, category);
    }

    /// <summary>
    ///     Selects a row in a category and scrolls the tree until the row of the category covers it.
    /// </summary>
    private static async Task ScrollUnderParentsAsync(MainWindow window, ExplorerRow row, CancellationToken cancellationToken)
    {
        await window.ScrollToAsync(row, cancellationToken);
        await window.SelectAsync(row, cancellationToken);
        var place = window.FindTreeRow(row).Bounds;
        GetScroll(window).Offset = new Vector(0, place.Y - place.Height);
        await window.WaitForRowsAsync(cancellationToken);
    }

    private static async Task ScrollByWheelAsync(MainWindow window, int stepCount, CancellationToken cancellationToken)
    {
        var point = window.GetPlace(window.FindVisible<TreeDataGrid>().Single()).Center;

        for (var step = 0; step < stepCount; step++)
        {
            window.MouseWheel(point, new Vector(0, -1));
            ConnectedDesktop.Settle();
        }

        await window.WaitForRowsAsync(cancellationToken);
    }

    private static TreeDataGridRow FindStickyRow(MainWindow window, ExplorerRow row)
    {
        return window.FindStickyTreeRows().Single(visibleRow => visibleRow.Model == row);
    }

    private static ScrollViewer GetScroll(MainWindow window)
    {
        return (ScrollViewer)window.FindVisible<TreeDataGrid>().Single().Scroll!;
    }
}
