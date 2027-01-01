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
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sections.Reference;
using RevitLookup.Desktop.Sections.Reference.Identifiers;
using RevitLookup.Desktop.Sections.Reference.Tree;
using RevitLookup.Desktop.Windows;
using TreeDataGrid.Controls.A.Primitives;

namespace RevitLookup.Desktop.Tests.Sections.Reference;

/// <summary>
///     Contains extension members for <see cref="LookupWindow" /> to use the section Reference as a person.
/// </summary>
internal static class ReferenceExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="LookupWindow" />.
    /// </summary>
    /// <param name="window">The visible window.</param>
    extension(LookupWindow window)
    {
        /// <summary>
        ///     Gets the section.
        /// </summary>
        public ReferenceViewModel Reference => (ReferenceViewModel)window.ViewModel.GetSection(Section.Reference);

        /// <summary>
        ///     Gets the visible table.
        /// </summary>
        public DataGrid Table => window.FindVisible<DataGrid>().Single();

        /// <summary>
        ///     Gets the names in the table in the order of the rows.
        /// </summary>
        public IReadOnlyList<string> TableNames => [..((DataGridCollectionView)window.Table.ItemsSource).Cast<IdentifierRow>().Select(static row => row.Name)];

        /// <summary>
        ///     Opens the section and waits until Revit returned every label and the number of the elements.
        /// </summary>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task OpenReferenceAsync(CancellationToken cancellationToken)
        {
            window.Resize(1200, 800);
            window.Open(Section.Reference);
            await window.WaitAsync(() => window.Reference.Rows.Count > 0 && window.Reference.Rows.All(static row => row.IsRead), cancellationToken);
        }

        /// <summary>
        ///     Waits until Revit returned the number of the elements.
        /// </summary>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task WaitForElementsAsync(CancellationToken cancellationToken)
        {
            return window.WaitAsync(() => !window.Reference.Inspector.CanCancel && window.Reference is { Failure: not null } or { Elements: { Identifier: null } or { IsCounting: false, Count: not null } }, cancellationToken);
        }

        /// <summary>
        ///     Finds an identifier among all classes.
        /// </summary>
        /// <param name="code">The name of the class and the name of the identifier, for example <c>BuiltInCategory.OST_Walls</c>.</param>
        /// <returns>The identifier.</returns>
        public IdentifierRow GetIdentifier(string code)
        {
            return window.Reference.Tree.Tree.Nodes.SelectMany(static node => node.Identifiers).First(identifier => identifier.Code == code);
        }

        /// <summary>
        ///     Finds the visible row of the table.
        /// </summary>
        /// <param name="name">The name of the identifier.</param>
        /// <returns>The row.</returns>
        public DataGridRow FindTableRow(string name)
        {
            return window.FindVisible<DataGridRow>().First(row => row.DataContext is IdentifierRow identifier && identifier.Name == name);
        }

        /// <summary>
        ///     Clicks a visible row of the table.
        /// </summary>
        /// <param name="name">The name of the identifier.</param>
        /// <param name="modifiers">The pressed modifiers.</param>
        /// <param name="count">The number of clicks.</param>
        public void ClickTableRow(string name, RawInputModifiers modifiers = RawInputModifiers.None, int count = 1)
        {
            window.ClickRow(window.FindTableRow(name), modifiers, count);
        }

        /// <summary>
        ///     Finds the visible row of the tree in its own place.
        /// </summary>
        /// <param name="name">The name in the row.</param>
        /// <returns>The row.</returns>
        public TreeDataGridRow FindNodeRow(string name)
        {
            return window.FindTreeRows().First(row => row.Model is IdentifierNode node && node.Name == name);
        }

        /// <summary>
        ///     Clicks a visible row of the tree.
        /// </summary>
        /// <param name="name">The name in the row.</param>
        public void ClickNode(string name)
        {
            window.ClickRow(window.FindNodeRow(name), RawInputModifiers.None, count: 1);
        }

        /// <summary>
        ///     Opens the object of an identifier from the table and waits for its members.
        /// </summary>
        /// <param name="code">The name of the class and the name of the identifier.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task OpenMembersAsync(string code, CancellationToken cancellationToken)
        {
            window.Reference.SelectedRow = window.GetIdentifier(code);
            window.Table.Focus();
            window.Press(PhysicalKey.Enter);
            await window.WaitForIdentifierAsync(code, cancellationToken);
        }

        /// <summary>
        ///     Waits until the section shows the object of an identifier or the reason of the failure.
        /// </summary>
        /// <param name="code">The name of the class and the name of the identifier.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task WaitForIdentifierAsync(string code, CancellationToken cancellationToken)
        {
            await window.WaitAsync(() => window.Reference is { OpenIdentifier: { } identifier, OpenMembersCommand.IsRunning: false } && identifier.Code == code, cancellationToken);
            await window.WaitForElementsAsync(cancellationToken);
        }

        private void ClickRow(Control row, RawInputModifiers modifiers, int count)
        {
            var bounds = window.GetBounds(row);
            var point = new Point(bounds.X + 60, bounds.Center.Y);

            for (var click = 0; click < count; click++)
            {
                window.MouseDown(point, MouseButton.Left, modifiers);
                window.MouseUp(point, MouseButton.Left, modifiers);
            }

            ConnectedDesktop.RunJobs();
        }
    }
}
