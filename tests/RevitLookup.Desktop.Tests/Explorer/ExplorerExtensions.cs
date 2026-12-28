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
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using RevitLookup.Desktop.Explorer;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Model.Elements;

namespace RevitLookup.Desktop.Tests.Explorer;

/// <summary>
///     Contains extension members for <see cref="MainWindow" /> and <see cref="ConnectedDesktop" /> to use the tree as a person.
/// </summary>
internal static class ExplorerExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="MainWindow" />.
    /// </summary>
    /// <param name="window">The visible window.</param>
    extension(MainWindow window)
    {
        /// <summary>
        ///     Gets the tree of the visible section.
        /// </summary>
        public ExplorerViewModel Explorer => window.ViewModel.Explorer!;

        /// <summary>
        ///     Gets the element IDs of the objects that the section shows.
        /// </summary>
        public IEnumerable<long?> SelectedElementIds => window.Explorer.SelectedObjects.Select(selectedObject => selectedObject.Element?.ElementId);

        /// <summary>
        ///     Finds the rows that the window draws.
        /// </summary>
        /// <returns>The rows from the top to the bottom.</returns>
        public IReadOnlyList<ExplorerRow> FindRows()
        {
            return window.FindVisible<TreeDataGridRow>()
                .OrderBy(row => window.GetPlace(row).Y)
                .Select(row => (ExplorerRow)row.Model!)
                .ToArray();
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
        ///     Runs the layout until a condition is true.
        /// </summary>
        /// <param name="condition">The condition.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task WaitAsync(Func<bool> condition, CancellationToken cancellationToken)
        {
            return ConnectedDesktop.WaitAsync(() =>
            {
                ConnectedDesktop.Settle();

                return condition();
            }, cancellationToken);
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
        ///     Clicks a row and waits until the section shows its object.
        /// </summary>
        /// <param name="row">The visible row.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <param name="modifiers">The pressed modifiers.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task SelectAsync(ExplorerRow row, CancellationToken cancellationToken, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            window.Click(row, modifiers);
            await window.Explorer.OpenSelectedRowsCommand.ExecutionTask!.WaitAsync(cancellationToken);
            ConnectedDesktop.Settle();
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
        ///     Clicks a row.
        /// </summary>
        /// <param name="row">The visible row.</param>
        /// <param name="modifiers">The pressed modifiers.</param>
        /// <param name="count">The number of clicks.</param>
        public void Click(ExplorerRow row, RawInputModifiers modifiers = RawInputModifiers.None, int count = 1)
        {
            var place = window.GetPlace(window.FindVisible<TreeDataGridRow>().Single(visibleRow => visibleRow.Model == row));
            var point = new Point(place.X + 80, place.Center.Y);

            for (var click = 0; click < count; click++)
            {
                window.MouseDown(point, MouseButton.Left, modifiers);
                window.MouseUp(point, MouseButton.Left, modifiers);
            }

            ConnectedDesktop.Settle();
        }

        /// <summary>
        ///     Opens the search, enters a text, and waits until the tree shows the result.
        /// </summary>
        /// <param name="text">The text.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task SearchAsync(string text, CancellationToken cancellationToken)
        {
            window.Press(PhysicalKey.K, RawInputModifiers.Control);
            window.KeyTextInput(text);
            window.Press(PhysicalKey.Enter);
            await window.Explorer.OpenMatchCommand.ExecutionTask!.WaitAsync(cancellationToken);
            ConnectedDesktop.Settle();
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
            return desktop.Addin.Revit.Session.Document!.FindElement(long.Parse(row.Description!, CultureInfo.InvariantCulture))!;
        }
    }
}
