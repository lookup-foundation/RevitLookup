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
using Avalonia;
using Avalonia.Headless;
using Avalonia.Input;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Explorer.Rows;
using RevitLookup.Desktop.Tests.Inspector;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Elements;
using TreeDataGrid.Controls.A.Primitives;

namespace RevitLookup.Desktop.Tests.Explorer;

using TreeDataGrid = global::TreeDataGrid.Controls.A.TreeDataGrid;

/// <summary>
///     Contains extension members for <see cref="LookupWindow" /> and <see cref="ConnectedDesktop" /> to use the tree as a person.
/// </summary>
internal static class ExplorerExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="LookupWindow" />.
    /// </summary>
    /// <param name="window">The visible window.</param>
    extension(LookupWindow window)
    {
        /// <summary>
        ///     Gets the tree of the visible section.
        /// </summary>
        public ExplorerViewModel Explorer => window.ViewModel.Explorer!;

        /// <summary>
        ///     Gets the element IDs of the objects that the section shows.
        /// </summary>
        public IEnumerable<long?> SelectedElementIds => window.Explorer.ObjectPath.SelectedObjects.Select(selectedObject => selectedObject.Element?.ElementId);

        /// <summary>
        ///     Finds the rows that the window draws in their own places.
        /// </summary>
        /// <returns>The rows from the top to the bottom. The list excludes the rows under the parents at the top of the tree.</returns>
        public IReadOnlyList<ExplorerRow> FindRows()
        {
            return window.FindTreeRows()
                .OrderBy(row => window.GetBounds(row).Y)
                .Select(row => (ExplorerRow)row.Model!)
                .ToArray();
        }

        /// <summary>
        ///     Finds the parents of the first row that the tree shows at its top.
        /// </summary>
        /// <returns>The rows from the top to the bottom.</returns>
        public IReadOnlyList<ExplorerRow> FindStickyRows()
        {
            return window.FindStickyTreeRows().Select(row => (ExplorerRow)row.Model!).ToArray();
        }

        /// <summary>
        ///     Finds a visible row.
        /// </summary>
        /// <param name="name">The name of the row.</param>
        /// <returns>The first row with the name.</returns>
        public ExplorerRow FindRow(string name)
        {
            return window.FindRows().First(row => row.Name == name);
        }

        /// <summary>
        ///     Finds the control of a row in its own place.
        /// </summary>
        /// <param name="row">The visible row.</param>
        /// <returns>The control.</returns>
        public TreeDataGridRow FindTreeRow(ExplorerRow row)
        {
            return window.FindTreeRows().Single(visibleRow => visibleRow.Model == row);
        }

        /// <summary>
        ///     Waits until each visible row has its content.
        /// </summary>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task WaitForRowsAsync(CancellationToken cancellationToken)
        {
            return window.WaitAsync(() => window.FindRows() is { Count: > 0 } rows && rows.All(row => row.IsLoaded), cancellationToken);
        }

        /// <summary>
        ///     Waits until the list shows all values of the open object and the tree has its row.
        /// </summary>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task WaitForObjectAsync(CancellationToken cancellationToken)
        {
            await window.WaitForMembersAsync(cancellationToken);
            await window.WaitForRowsAsync(cancellationToken);
            await window.WaitAsync(() => !window.Explorer.RowSelection.IsFindingRows, cancellationToken);
            ConnectedDesktop.RunJobs();
        }

        /// <summary>
        ///     Waits until the tree marks several open objects and Revit describes all of them.
        /// </summary>
        /// <param name="selectedRowCount">The number of the rows that the tree selects.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task WaitForSelectionAsync(int selectedRowCount, CancellationToken cancellationToken)
        {
            await window.WaitAsync(() => window.Explorer.Tree.SelectedRows.Count == selectedRowCount && window.Explorer.ObjectPath.SelectedObjects.Count == window.Explorer.ObjectPath.ObjectIds.Count, cancellationToken);
            await window.WaitForRowsAsync(cancellationToken);
        }

        /// <summary>
        ///     Clicks a row and waits until the section shows its object.
        /// </summary>
        /// <param name="row">The visible row.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <param name="modifiers">The pressed modifiers.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task SelectAsync(ExplorerRow row, CancellationToken cancellationToken, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            window.Click(row, modifiers);
            await window.Explorer.Navigator.Change.WaitAsync(cancellationToken);
            ConnectedDesktop.RunJobs();
        }

        /// <summary>
        ///     Expands a branch with the keyboard and waits until its rows load.
        /// </summary>
        /// <param name="row">The visible branch.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task ExpandAsync(ExplorerRow row, CancellationToken cancellationToken)
        {
            window.Click(row);
            window.Press(PhysicalKey.ArrowRight);
            await window.WaitForRowsAsync(cancellationToken);
        }

        /// <summary>
        ///     Expands the branches above a row, scrolls to the row, and waits until the visible rows load.
        /// </summary>
        /// <param name="row">The row.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task ScrollToAsync(ExplorerRow row, CancellationToken cancellationToken)
        {
            var rowIndex = window.Explorer.Tree.ExpandParents([row]);
            ConnectedDesktop.RunJobs();
            window.FindVisible<TreeDataGrid>().Single().RowsPresenter!.BringIntoView(rowIndex);
            await window.WaitForRowsAsync(cancellationToken);
        }

        /// <summary>
        ///     Clicks a row.
        /// </summary>
        /// <param name="row">The visible row.</param>
        /// <param name="modifiers">The pressed modifiers.</param>
        /// <param name="count">The number of clicks.</param>
        public void Click(ExplorerRow row, RawInputModifiers modifiers = RawInputModifiers.None, int count = 1)
        {
            var bounds = window.GetBounds(window.FindTreeRow(row));
            var point = new Point(bounds.X + 80, bounds.Center.Y);

            for (var click = 0; click < count; click++)
            {
                window.MouseDown(point, MouseButton.Left, modifiers);
                window.MouseUp(point, MouseButton.Left, modifiers);
            }

            ConnectedDesktop.RunJobs();
        }

        /// <summary>
        ///     Opens the search, enters a text, and waits until the tree shows the result.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task SearchAsync(string text, CancellationToken cancellationToken)
        {
            var explorer = window.Explorer;
            window.Press(PhysicalKey.K, RawInputModifiers.Control);
            window.KeyTextInput(text);
            window.Press(PhysicalKey.Enter);
            await explorer.OpenMatchCommand.ExecutionTask!.WaitAsync(cancellationToken);
            ConnectedDesktop.RunJobs();
        }
    }

    /// <summary>
    ///     Defines extensions for <see cref="ConnectedDesktop" />.
    /// </summary>
    /// <param name="desktop">The window process with the emulated Revit.</param>
    extension(ConnectedDesktop desktop)
    {
        /// <summary>
        ///     Finds the element of a row whose text at the right is an element ID.
        /// </summary>
        /// <param name="row">The row.</param>
        /// <returns>The element.</returns>
        public SampleElement FindElement(ExplorerRow row)
        {
            return desktop.Addin.Revit.Session.ActiveDocument!.FindElement(long.Parse(row.Description!, CultureInfo.InvariantCulture))!;
        }
    }
}
