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
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using LookupFoundation.UI.Avalonia.Controls;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Tests.Menus;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Editing;
using RevitLookup.Playground.Model.Elements;
using TUnit.Core.Executors;

namespace RevitLookup.Desktop.Tests.Deletion;

[NotInParallel("headless")]
[TestExecutor<HeadlessTestExecutor>]
internal sealed class ElementDeletionTests
{
    [Test]
    public async Task PressDelete_ElementInTree_RemovesRowUntilUndo(CancellationToken cancellationToken)
    {
        // Arrange
        using var desktop = await ConnectedDesktop.StartAsync(cancellationToken);
        var window = await desktop.RequestWindowAsync(cancellationToken);
        var levels = await ExpandLevelsAsync(window, cancellationToken);
        var level = desktop.FindElement(levels.Children[1]);
        await window.SelectAsync(levels.Children[1], cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);
        var rowCount = levels.Children.Length;
        var nextRow = levels.Children[2];
        var members = window.Members;

        // Act
        window.Press(PhysicalKey.Delete);
        await window.WaitAsync(() => window.FindVisible<ContentDialog>().Any(), cancellationToken);
        var dialog = window.FindVisible<ContentDialog>().Single();
        var texts = ($"{dialog.Title}", $"{dialog.Content}");
        window.Click(FindButton(dialog, "Delete"));
        await window.WaitAsync(() => window.Inspector.CurrentStep!.Failure is not null && !window.Explorer.LoadCommand.IsRunning, cancellationToken);
        var remainingCount = levels.Children.Length;
        var failure = window.Inspector.CurrentStep!.Failure!.Title;
        var focusedRow = window.FindVisible<TreeDataGridRow>().SingleOrDefault(static row => row.IsKeyboardFocusWithin)?.Model;
        desktop.Addin.Revit.Undo();
        await window.WaitAsync(() => window.Inspector.CurrentStep!.Failure is null && window.Explorer.Tree.SelectedRows.Count == 1, cancellationToken);
        await window.WaitForMembersAsync(cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(texts).IsEqualTo(($"Delete Level {level.Id}?", "Revit also deletes the elements that depend on it. You can undo the change in Revit."));
            await Assert.That(remainingCount).IsEqualTo(rowCount - 1);
            await Assert.That(failure).IsEqualTo("The object is deleted");
            await Assert.That(focusedRow).IsEqualTo(nextRow).Because("the next key acts on the row at the same place");
            await Assert.That(levels.Children.Length).IsEqualTo(rowCount);
            await Assert.That(window.SelectedElementIds).IsEquivalentTo(new long?[] { level.Id });
            await Assert.That(window.Members).IsEquivalentTo(members).Because("the list shows the values in the same rows");
        }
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
        var document = desktop.Addin.Revit.Session.Document!;
        var window = await desktop.RequestWindowAsync(cancellationToken, desktop.Walls[0], document.ActiveView);
        await window.WaitForSelectionAsync(selectedRowCount: 2, cancellationToken);

        // Act
        window.Explorer.DeleteCommand.Execute(null);
        await window.WaitAsync(() => window.FindVisible<ContentDialog>().Any(), cancellationToken);
        var dialog = window.FindVisible<ContentDialog>().Single();
        var title = $"{dialog.Title}";
        window.Click(FindButton(dialog, "Delete"));
        await window.WaitAsync(() => window.Explorer.ErrorMessage is not null, cancellationToken);

        // Assert
        using (Assert.Multiple())
        {
            await Assert.That(title).IsEqualTo("Delete 2 elements?");
            await Assert.That(window.Explorer.ErrorMessage).IsEqualTo("ElementId cannot be deleted.");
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
        var type = desktop.Addin.Revit.Session.Document!.FindElement(long.Parse(window.GetMember("WallType").Text!.Split("ID")[1], CultureInfo.InvariantCulture))!;

        // Act
        await window.OpenMenuAsync(window.FindListRow("WallType"), cancellationToken);
        await window.WaitAsync(() => window.MenuTexts.Contains("Delete (Delete)"), cancellationToken);
        window.ClickMenu("Delete");
        await window.WaitAsync(() => window.FindVisible<ContentDialog>().Any(), cancellationToken);
        window.Click(FindButton(window.FindVisible<ContentDialog>().Single(), "Delete"));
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
        var document = desktop.Addin.Revit.Session.Document!;
        var selectedRow = levels.Children[2];
        var nextRow = levels.Children[3];
        var unloadedCount = 0;
        window.Explorer.Tree.Root.Children[0].PropertyChanged += (_, _) => unloadedCount += window.FindRows().Count(static row => !row.IsLoaded);

        // Act
        EmulatedEditing.Delete(desktop.Addin.Revit, [document.GetElements("Levels")[0]]);
        await window.WaitAsync(() => levels.Children[1] == selectedRow && !window.Explorer.LoadCommand.IsRunning, cancellationToken);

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

    private static async Task<ExplorerRow> ExpandLevelsAsync(MainWindow window, CancellationToken cancellationToken)
    {
        await window.WaitForRowsAsync(cancellationToken);
        var branch = window.FindRow("Levels");
        await window.ExpandAsync(branch, cancellationToken);

        return branch;
    }

    private static Button FindButton(ContentDialog dialog, string text)
    {
        return dialog.FindVisible<Button>().Single(button => button.Content as string == text);
    }
}
