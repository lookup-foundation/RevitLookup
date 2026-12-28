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

using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Tests.Inspector;

/// <summary>
///     Contains extension members for the content of the section Model.
/// </summary>
internal static class InspectorExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="MainWindow" />.
    /// </summary>
    /// <param name="window">The visible window.</param>
    extension(MainWindow window)
    {
        /// <summary>
        ///     Gets the members of the open object in the order of the list.
        /// </summary>
        public IReadOnlyList<MemberRow> Members => window.Inspector.CurrentStep?.Rows.OfType<MemberRow>().ToArray() ?? [];

        /// <summary>
        ///     Gets the list of the members or the items.
        /// </summary>
        public ListBox RowList => window.FindVisible<RowListView>().Single().FindVisible<ListBox>().Single();

        /// <summary>
        ///     Gets the rows on the screen.
        /// </summary>
        public IReadOnlyList<InspectorRow> VisibleRows
        {
            get
            {
                var panel = (VirtualizingStackPanel)window.RowList.ItemsPanelRoot!;

                return window.Inspector.CurrentStep!.Rows.Take(panel.FirstRealizedIndex..(panel.LastRealizedIndex + 1)).ToArray();
            }
        }

        /// <summary>
        ///     Finds a member of the open object.
        /// </summary>
        /// <param name="name">The name in the list.</param>
        /// <returns>The first member with the name.</returns>
        public MemberRow GetMember(string name)
        {
            return window.Members.First(member => member.Name == name);
        }

        /// <summary>
        ///     Finds the visible row of the list.
        /// </summary>
        /// <param name="name">The name in the row.</param>
        /// <returns>The container of the row.</returns>
        public ListBoxItem FindRow(string name)
        {
            return window.RowList.FindVisible<ListBoxItem>().First(item => item.Content is InspectorRow row && row.Name == name);
        }

        /// <summary>
        ///     Clicks the center of a control.
        /// </summary>
        /// <param name="control">The control.</param>
        /// <param name="modifiers">The modifiers.</param>
        public void Click(Control control, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            var point = window.GetPlace(control).Center;
            window.MouseDown(point, MouseButton.Left, modifiers);
            window.MouseUp(point, MouseButton.Left, modifiers);
            ConnectedDesktop.Settle();
        }

        /// <summary>
        ///     Selects a row and gives it the keyboard focus.
        /// </summary>
        /// <param name="name">The name in the row.</param>
        public void Select(string name)
        {
            var row = window.FindRow(name);
            window.Inspector.CurrentStep!.SelectedRow = (InspectorRow)row.Content!;
            row.Focus();
            ConnectedDesktop.Settle();
        }

        /// <summary>
        ///     Waits for a state of the window.
        /// </summary>
        /// <param name="condition">The function that checks the state.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task WaitAsync(Func<bool> condition, CancellationToken cancellationToken)
        {
            return ConnectedDesktop.WaitAsync(() =>
            {
                ConnectedDesktop.Settle();

                return window.IsVisible && condition();
            }, cancellationToken);
        }

        /// <summary>
        ///     Waits until Revit returns all values of the open object.
        /// </summary>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task WaitForMembersAsync(CancellationToken cancellationToken)
        {
            return window.WaitAsync(() => window.Members is { Count: > 0 } members && members.All(member => !member.IsUnread) && window.Inspector.OpenedObject is not null, cancellationToken);
        }
    }
}
