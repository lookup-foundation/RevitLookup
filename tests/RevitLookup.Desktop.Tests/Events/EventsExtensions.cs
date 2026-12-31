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
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using RevitLookup.Desktop.Events;
using RevitLookup.Desktop.Profiler;
using RevitLookup.Desktop.Windows;
using RevitLookup.Desktop.Windows.BottomPanel;

namespace RevitLookup.Desktop.Tests.Events;

/// <summary>
///     Contains extension members for <see cref="MainWindow" /> to use the panel at the bottom as a person.
/// </summary>
internal static class EventsExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="MainWindow" />.
    /// </summary>
    /// <param name="window">The visible window.</param>
    extension(MainWindow window)
    {
        /// <summary>
        ///     Gets the panel at the bottom of the window.
        /// </summary>
        public BottomPanelViewModel BottomPanel => window.ViewModel.BottomPanel;

        /// <summary>
        ///     Finds the button of the status bar that opens a tab of the panel.
        /// </summary>
        /// <param name="name">The name of the tab.</param>
        /// <returns>The button, or <see langword="null" /> if it is hidden.</returns>
        public ToggleButton? FindTab(string name)
        {
            return window.FindVisible<StatusBarView>().SelectMany(static statusBar => statusBar.FindVisible<ToggleButton>()).SingleOrDefault(button => button.FindVisible<TextBlock>().Any(text => text.Text == name));
        }

        /// <summary>
        ///     Gets the visible table of the panel.
        /// </summary>
        public DataGrid BottomTable => window.FindVisible<BottomPanelView>().Single().FindVisible<DataGrid>().Single();

        /// <summary>
        ///     Opens the events, turns on the recording, and waits until Revit accepts the selection.
        /// </summary>
        /// <param name="desktop">The window process.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>
        ///     A task that represents the asynchronous operation.
        ///     The task result contains the events of the window.
        /// </returns>
        public async Task<EventsViewModel> RecordEventsAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
        {
            window.BottomPanel.OpenTab = BottomPanelTab.Events;
            window.BottomPanel.Events.IsRecording = true;
            await window.WaitAsync(() => desktop.Addin.Events.SubscribedNames.Count > 1, cancellationToken);

            return window.BottomPanel.Events;
        }

        /// <summary>
        ///     Opens the profiler.
        /// </summary>
        /// <returns>The evaluated members of the open object.</returns>
        public ProfilerViewModel OpenProfiler()
        {
            window.BottomPanel.OpenTab = BottomPanelTab.Profiler;
            ConnectedDesktop.Settle();

            return (ProfilerViewModel)window.FindVisible<ProfilerView>().Single().DataContext!;
        }

        /// <summary>
        ///     Waits until the table shows the values of the visible events.
        /// </summary>
        /// <param name="count">The number of the rows.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task WaitForEventsAsync(int count, CancellationToken cancellationToken)
        {
            return window.WaitAsync(() => window.BottomPanel.Events.Rows.Count == count && window.BottomTable.FindVisible<DataGridRow>().Select(row => row.DataContext).OfType<EventRow>().All(row => !row.IsUnread), cancellationToken);
        }

        /// <summary>
        ///     Clicks a row of the panel.
        /// </summary>
        /// <param name="item">The event or the member.</param>
        /// <param name="count">The number of clicks.</param>
        public void ClickTableRow(object item, int count = 1)
        {
            var point = window.GetPlace(window.FindTableRow(item)).Center;

            for (var click = 0; click < count; click++)
            {
                window.MouseDown(point, MouseButton.Left);
                window.MouseUp(point, MouseButton.Left);
            }

            ConnectedDesktop.Settle();
        }

        /// <summary>
        ///     Finds the visible row of the panel.
        /// </summary>
        /// <param name="item">The event or the member.</param>
        /// <returns>The row of the table.</returns>
        public DataGridRow FindTableRow(object item)
        {
            return window.BottomTable.GetVisualDescendants().OfType<DataGridRow>().Single(row => row.IsVisible && row.DataContext == item);
        }
    }
}
