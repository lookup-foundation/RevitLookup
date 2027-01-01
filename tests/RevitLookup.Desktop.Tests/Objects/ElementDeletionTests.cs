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

using System.Globalization;
using Avalonia.Controls;
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Controls;
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Desktop.Explorer.Rows;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Inspector.Comparison;
using RevitLookup.Desktop.Tests.Objects.Menus;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Editing;
using TreeDataGrid.Controls.A.Primitives;
using TUnit.Assertions.Enums;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Objects;

using TreeDataGrid = global::TreeDataGrid.Controls.A.TreeDataGrid;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ElementDeletionTests
{
    [Test]
    public async Task PressDelete_ElementInTree_OpensNextElement(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var levels = await ExpandLevelsAsync(window, cancellationToken);
        var level = desktop.FindElement(levels.Children[1]);
        var nextLevel = desktop.FindElement(levels.Children[2]);
        await window.SelectAsync(levels.Children[1], cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);
        var rowCount = levels.Children.Length;
        var nextRow = levels.Children[2];
        var states = new List<(int RowCount, string? Failure)>();

        // Act
        window.Press(PhysicalKey.Delete);
        var texts = await ConfirmAsync(window, cancellationToken);
        await window.WaitAsync(() =>
        {
            states.Add((window.Explorer.Tree.SelectedRows.Count, window.Inspector.CurrentStep!.Failure?.Title));

            return window.SelectedElementIds.SequenceEqual([nextLevel.Id]) && window.Inspector.ObjectIds.SequenceEqual(window.Explorer.ObjectPath.ObjectIds);
        }, cancellationToken);

        var remainingCount = levels.Children.Length;
        var focusedRow = window.FindVisible<TreeDataGridRow>().SingleOrDefault(static row => row.IsKeyboardFocusWithin)?.Model;
        desktop.Addin.Revit.Undo();
        await window.WaitAsync(() => levels.Children.Length == rowCount && window.Explorer.Loader.Loading.IsCompleted, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts).IsEqualTo(($"Delete Level {level.Id}?", "Revit also deletes the elements that depend on it. You can undo the change in Revit."));
            await Assert.That(states).All(static state => state == (1, null)).Because("a person sees the values of the deleted level until the ones of the next level");
            await Assert.That(remainingCount).IsEqualTo(rowCount - 1);
            await Assert.That(focusedRow).IsEqualTo(nextRow).Because("the next key acts on the selected row");
            await Assert.That(desktop.FindElement(levels.Children[1])).IsEqualTo(level).Because("the undo returns the row to its place");
            await Assert.That(window.Explorer.Tree.SelectedRows).IsEquivalentTo([nextRow]);
            await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { nextLevel.Id });
            await Assert.That(window.Inspector.CurrentStep!.Failure).IsNull();
        }
    }

    [Test]
    public async Task Delete_LastElementInCollapsedBranch_OpensPreviousElement(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var levels = await ExpandLevelsAsync(window, cancellationToken);
        var previousRow = levels.Children[^2];
        await window.SelectAsync(levels.Children[^1], cancellationToken);
        window.Explorer.Tree.Toggle(levels);

        // Act
        window.Explorer.DeleteCommand.Execute(null);
        await ConfirmAsync(window, cancellationToken);
        await window.WaitAsync(() => window.SelectedElementIds.SequenceEqual([desktop.FindElement(previousRow).Id]), cancellationToken);

        // Assert
        await Assert.That(window.Explorer.Tree.SelectedRows).IsEquivalentTo([previousRow]);
        await Assert.That(levels.Children[^1]).IsEqualTo(previousRow);
    }

    [Test]
    public async Task Delete_FoundElement_OpensNextMatch(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.SearchAsync("Level", cancellationToken);
        var row = window.FindRows().First(static row => row.Name == "Level 2");
        var level = desktop.FindElement(row);
        var nextRow = row.Parent!.Children[row.Index + 1];
        var nextLevel = desktop.FindElement(nextRow);
        await window.SelectAsync(row, cancellationToken);

        // Act
        window.Explorer.DeleteCommand.Execute(null);
        await ConfirmAsync(window, cancellationToken);
        await window.WaitAsync(() => window.SelectedElementIds.SequenceEqual([nextLevel.Id]) && window.Explorer.Loader.Loading.IsCompleted, cancellationToken);
        var selectedMatches = window.Explorer.Tree.SelectedRows;
        window.Explorer.CloseSearchCommand.Execute(null);
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows is [{ Parent.Name: "Levels" }], cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(selectedMatches).IsEquivalentTo([nextRow]);
            await Assert.That(desktop.FindElement(window.Explorer.Tree.SelectedRows.Single())).IsEqualTo(nextLevel);
            await Assert.That(window.Explorer.Tree.SelectedRows.Single().Parent!.Children.Select(static child => child.Description)).DoesNotContain(level.Description);
            await Assert.That(window.Inspector.CurrentStep!.Failure).IsNull();
        }
    }

    [Test]
    public async Task CloseSearch_RunningDeletionOfFoundElement_ShowsReason(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        await window.SearchAsync("Level", cancellationToken);
        var row = window.FindRows().First(static row => row.Name == "Level 2");
        var level = desktop.FindElement(row);
        await window.SelectAsync(row, cancellationToken);
        window.Explorer.DeleteCommand.Execute(null);
        await window.WaitAsync(() => window.FindVisible<ContentDialog>().Any(), cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = true;
        await ConfirmAsync(window, cancellationToken);
        await window.WaitAsync(() => desktop.Addin.IsWaiting(requestCount: 1), cancellationToken);

        // Act
        window.Explorer.CloseSearchCommand.Execute(null);
        ConnectedDesktop.RunJobs();
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitAsync(() => window.Inspector.CurrentStep!.Failure is not null && window.Explorer.Loader.Loading.IsCompleted, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(level.IsDeleted).IsTrue();
            await Assert.That(window.Inspector.CurrentStep!.Failure!.Title).IsEqualTo("The object is deleted");
            await Assert.That(window.Explorer.Tree.SelectedRows).IsEmpty().Because("the whole tree has no row at the place of the match");
        }
    }

    [Test]
    public async Task Delete_SelectedElements_OpensNextElement(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0], desktop.Walls[1]);
        await window.WaitForSelectionAsync(selectedRowCount: 2, cancellationToken);
        var row = window.Explorer.Tree.SelectedRows[0];
        var remainingRows = row.Parent!.Children.Except(window.Explorer.Tree.SelectedRows).ToArray();
        var nextRow = remainingRows[Math.Min(row.Index, remainingRows.Length - 1)];

        // Act
        window.Explorer.DeleteCommand.Execute(null);
        var (title, _) = await ConfirmAsync(window, cancellationToken);
        await window.WaitAsync(() => window.Explorer.ObjectPath.ObjectIds.Count == 1, cancellationToken);
        await window.WaitForSelectionAsync(selectedRowCount: 1, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(title).IsEqualTo("Delete 2 elements?");
            await Assert.That(window.Explorer.Tree.SelectedRows).IsEquivalentTo([nextRow]);
            await Assert.That(window.Inspector.ObjectIds).IsEquivalentTo(window.Explorer.ObjectPath.ObjectIds);
            await Assert.That(window.Inspector.CurrentStep!.Failure).IsNull();
        }
    }

    [Test]
    public async Task PressDelete_SelectedRowsOfTable_ShowsDeletedRowsUntilUndo(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var walls = desktop.Walls.Take(5).ToArray();
        string?[] remainingIds = [$"{walls[0].Id}", $"{walls[2].Id}", $"{walls[4].Id}"];
        var window = await desktop.RequestWindowAsync(cancellationToken, walls);
        await window.WaitForSetAsync(walls.Length, cancellationToken);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        ConnectedDesktop.RunJobs();
        window.ShowColumn("Unconnected Height");
        var cells = window.GetCells("Unconnected Height");
        window.Click(cells[1]);
        window.Click(cells[3], RawInputModifiers.Control);

        // Act
        window.Press(PhysicalKey.Delete);
        var (title, _) = await ConfirmAsync(window, cancellationToken);
        await window.WaitAsync(() => window.Comparison.ComparedObjects.UnreadableCount == 2, cancellationToken);
        await window.WaitForSetAsync(walls.Length - 2, cancellationToken);
        await window.WaitAsync(() => window.Explorer.Tree.SelectedRows.Count == walls.Length - 2, cancellationToken);
        var deletedRows = window.Comparison.Rows.OfType<ItemRow>().Select(static row => row.Failure == InspectorFailure.ObjectDeleted).ToArray();
        var selectedNames = window.Explorer.Tree.SelectedRows.Select(static row => row.Name).ToArray();
        desktop.Addin.Revit.Undo();
        await window.WaitForSetAsync(walls.Length, cancellationToken);
        await window.WaitForSelectionAsync(walls.Length, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(title).IsEqualTo("Delete 2 elements?");
            await Assert.That(deletedRows).IsEquivalentTo([false, true, false, true, false], CollectionOrdering.Matching);
            await Assert.That(selectedNames).IsEquivalentTo(remainingIds).Because("the name of a wall without a mark is its ID");
            await Assert.That(window.Comparison.ComparedObjects.UnreadableCount).IsEqualTo(0);
        }
    }

    [Test]
    public async Task Delete_AllObjectsOfOpenBranch_OpensNextBranch(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        await window.WaitForRowsAsync(cancellationToken);
        var branch = window.FindRow("Generic Models");
        var nextBranch = branch.Parent!.Children[branch.Index + 1];
        await window.SelectAsync(branch, cancellationToken);
        await window.WaitAsync(() => window.Explorer.ObjectPath.Branch is not null && window.Inspector.ObjectIds.SequenceEqual(window.Explorer.ObjectPath.ObjectIds), cancellationToken);
        await window.WaitForSetAsync(window.Explorer.ObjectPath.ObjectIds.Count, cancellationToken);
        window.Inspector.Comparison.Layout = ComparisonLayout.Table;
        ConnectedDesktop.RunJobs();
        window.FindVisible<ObjectTableView>().Single().Objects.SelectAll();

        // Act
        window.Inspector.DeleteCommand.Execute(null);
        await ConfirmAsync(window, cancellationToken);
        await window.WaitAsync(() => window.Explorer.ObjectPath.Branch?.Name == nextBranch.Name, cancellationToken);

        // Assert
        await Assert.That(window.Explorer.Tree.SelectedRows).IsEquivalentTo([nextBranch]);
        await Assert.That(window.Explorer.Tree.Contains(branch)).IsFalse();
    }

    [Test]
    public async Task Delete_OpenDialogInRevit_ShowsOneMessage(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken, timeProvider: new FakeTimeProvider());
        var wall = desktop.Walls[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForMembersAsync(cancellationToken);
        window.Explorer.DeleteCommand.Execute(null);
        await window.WaitAsync(() => window.FindVisible<ContentDialog>().Any(), cancellationToken);
        desktop.Addin.Revit.IsDialogOpen = true;

        // Act
        await ConfirmAsync(window, cancellationToken);
        await desktop.ReportWaitAsync(cancellationToken);
        var titles = window.FindVisible<InfoBar>().Select(static infoBar => infoBar.Title).ToArray();
        desktop.Addin.Revit.IsDialogOpen = false;
        await window.WaitAsync(() => wall.IsDeleted && !window.FindVisible<InfoBar>().Any(), cancellationToken);

        // Assert
        await Assert.That(titles).IsEquivalentTo(new string?[] { "Waiting for Revit" });
    }

    [Test]
    public async Task DeleteInRevit_OpenElement_ShowsReasonUntilUndo(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Walls[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForSelectionAsync(selectedRowCount: 1, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);
        var members = window.Members;

        // Act
        ModelCommands.Delete(desktop.Addin.Revit, [wall]);
        await window.WaitAsync(() => window.Inspector.CurrentStep!.Failure is not null && window.Explorer.Tree.SelectedRows.Count == 0, cancellationToken);
        var failure = window.Inspector.CurrentStep!.Failure!.Title;
        desktop.Addin.Revit.Undo();
        await window.WaitAsync(() => window.Inspector.CurrentStep!.Failure is null && window.Explorer.Tree.SelectedRows.Count == 1, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(failure).IsEqualTo("The object is deleted");
            await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { wall.Id });
            await Assert.That(window.Members).IsEquivalentTo(members).Because("the list shows the values in the same rows");
        }
    }

    [Test]
    [Arguments(1)]
    [Arguments(3)]
    public async Task PressDelete_PlainValueInList_DoesNothing(int wallCount, CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, [..desktop.Walls.Take(wallCount)]);
        await window.WaitForSelectionAsync(wallCount, cancellationToken);
        await window.WaitAsync(() => window.Inspector.CurrentStep!.Rows.Any(static row => row is { Name: "Width", IsUnread: false }), cancellationToken);
        window.Select("Width");

        // Act
        window.Press(PhysicalKey.Delete);
        await window.Inspector.DeleteCommand.ExecutionTask!.WaitAsync(cancellationToken);
        await window.OpenMenuAsync(window.FindListRow("Width"), cancellationToken);

        // Assert
        await Assert.That(window.MenuTexts).DoesNotContain("Delete (Delete)");
        await Assert.That(window.FindVisible<ContentDialog>()).IsEmpty();
    }

    [Test]
    public async Task PressDelete_ElementInList_AsksAboutThisElement(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0]);
        await window.WaitForMembersAsync(cancellationToken);
        window.Select("WallType");

        // Act
        window.Press(PhysicalKey.Delete);
        var (title, _) = await ConfirmAsync(window, cancellationToken);

        // Assert
        await Assert.That(title).StartsWith("Delete WallType");
    }

    [Test]
    public async Task PressDelete_CanceledDialog_SendsNoRequest(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var levels = await ExpandLevelsAsync(window, cancellationToken);
        await window.SelectAsync(levels.Children[1], cancellationToken);
        window.Press(PhysicalKey.Delete);
        await window.WaitAsync(() => window.FindVisible<ContentDialog>().Any(), cancellationToken);

        // Act
        window.Press(PhysicalKey.Enter);
        await window.WaitAsync(() => !window.FindVisible<ContentDialog>().Any(), cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(desktop.Requests!.Count("editing/delete")).IsEqualTo(0).Because("the key Enter selects the safe button");
            await Assert.That(window.FindVisible<TreeDataGrid>().Single().IsKeyboardFocusWithin).IsTrue();
        }
    }

    [Test]
    public async Task Delete_SetWithProtectedElement_DeletesNone(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.ActiveDocument!;
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0], document.ActiveView);
        await window.WaitForSelectionAsync(selectedRowCount: 2, cancellationToken);

        // Act
        window.Explorer.DeleteCommand.Execute(null);
        var (title, _) = await ConfirmAsync(window, cancellationToken);
        await window.WaitAsync(() => window.Explorer.Runner.ErrorMessage is not null, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(title).IsEqualTo("Delete 2 elements?");
            await Assert.That(window.Explorer.Runner.ErrorMessage).IsEqualTo("ElementId cannot be deleted.");
            await Assert.That(window.FindVisible<Button>()).DoesNotContain(static button => button.Content is "Try Again").Because("the button reads the rows");
            await Assert.That(document.FindElement(desktop.Walls[0].Id)).IsNotNull();
        }
    }

    [Test]
    public async Task Delete_ValueOfRow_DeletesItInPlaceOfOpenObject(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var wall = desktop.Walls[0];
        var window = await desktop.RequestWindowAsync(cancellationToken, wall);
        await window.WaitForMembersAsync(cancellationToken);
        var type = desktop.Addin.Revit.Session.ActiveDocument!.FindElement(long.Parse(window.GetMember("WallType").Text!.Split("ID")[1], CultureInfo.InvariantCulture))!;

        // Act
        await window.OpenMenuAsync(window.FindListRow("WallType"), cancellationToken);
        await window.WaitAsync(() => window.MenuTexts.Contains("Delete (Delete)"), cancellationToken);
        window.ClickMenu("Delete");
        await ConfirmAsync(window, cancellationToken);
        await window.WaitAsync(() => type.IsDeleted, cancellationToken);

        // Assert
        await Assert.That(desktop.Requests!.Count("editing/delete")).IsEqualTo(1);
    }

    [Test]
    public async Task DeleteInRevit_RowAboveVisibleOnes_PreservesTree(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var levels = await ExpandLevelsAsync(window, cancellationToken);
        await window.SelectAsync(levels.Children[2], cancellationToken);
        await window.WaitForObjectAsync(cancellationToken);
        var document = desktop.Addin.Revit.Session.ActiveDocument!;
        var selectedRow = levels.Children[2];
        var nextRow = levels.Children[3];
        var unloadedCount = 0;
        window.Explorer.Tree.Root.Children[0].PropertyChanged += (_, _) => unloadedCount += window.FindRows().Count(static row => !row.IsLoaded);

        // Act
        ModelCommands.Delete(desktop.Addin.Revit, [document.GetElements("Levels")[0]]);
        await window.WaitAsync(() => levels.Children[1] == selectedRow && window.Explorer.Loader.Loading.IsCompleted, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(window.Explorer.Tree.SelectedRows).IsEquivalentTo([selectedRow]);
            await Assert.That(window.FindTreeRow(selectedRow).IsKeyboardFocusWithin).IsTrue();
            await Assert.That(levels.Children[2]).IsEqualTo(nextRow);
            await Assert.That(window.FindRows()).All(static row => row.IsLoaded);
            await Assert.That(unloadedCount).IsEqualTo(0);
            await Assert.That(window.Inspector.CurrentStep!.Failure).IsNull();
        }
    }

    private static async Task<ExplorerRow> ExpandLevelsAsync(LookupWindow window, CancellationToken cancellationToken)
    {
        await window.WaitForRowsAsync(cancellationToken);
        var branch = window.FindRow("Levels");
        await window.ExpandAsync(branch, cancellationToken);

        return branch;
    }

    /// <summary>
    ///     Selects the button Delete in the dialog.
    /// </summary>
    /// <returns>The title and the text of the dialog.</returns>
    private static async Task<(string Title, string Content)> ConfirmAsync(LookupWindow window, CancellationToken cancellationToken)
    {
        await window.WaitAsync(() => window.FindVisible<ContentDialog>().Any(), cancellationToken);
        var dialog = window.FindVisible<ContentDialog>().Single();
        var texts = ($"{dialog.Title}", $"{dialog.Content}");
        window.Click(FindButton(dialog, "Delete"));

        return texts;
    }

    private static Button FindButton(ContentDialog dialog, string text)
    {
        return dialog.FindVisible<Button>().Single(button => button.Content as string == text);
    }
}
