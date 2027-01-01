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
using RevitLookup.Desktop.BottomPanel;
using RevitLookup.Desktop.BottomPanel.Events;
using RevitLookup.Desktop.BottomPanel.Profiler;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Tests.BottomPanel.Events;

internal static class EventsExtensions
{
    extension(LookupWindow window)
    {
        public BottomPanelViewModel BottomPanel => window.ViewModel.BottomPanel;

        public ToggleButton? FindTab(string name)
        {
            return window.FindVisible<StatusBarView>().SelectMany(static statusBar => statusBar.FindVisible<ToggleButton>()).SingleOrDefault(button => button.FindVisible<TextBlock>().Any(text => text.Text == name));
        }

        public DataGrid BottomTable => window.FindVisible<BottomPanelView>().Single().FindVisible<DataGrid>().Single();

        public IReadOnlyList<object> VisibleTableRows
        {
            get
            {
                var table = window.GetBounds(window.BottomTable);

                return window.BottomTable.FindVisible<DataGridRow>().Where(row => table.Contains(window.GetBounds(row))).OrderBy(static row => row.Index).Select(static row => row.DataContext!).ToArray();
            }
        }

        public async Task<EventsViewModel> RecordEventsAsync(ConnectedDesktop desktop, CancellationToken cancellationToken)
        {
            window.BottomPanel.OpenTab = BottomPanelTab.Events;
            window.BottomPanel.Events.IsRecording = true;
            await window.WaitAsync(() => desktop.Addin.Events.SubscribedNames.Count > 1, cancellationToken);

            return window.BottomPanel.Events;
        }

        public ProfilerViewModel OpenProfiler()
        {
            window.BottomPanel.OpenTab = BottomPanelTab.Profiler;
            ConnectedDesktop.RunJobs();

            return (ProfilerViewModel)window.FindVisible<ProfilerView>().Single().DataContext!;
        }

        public Task WaitForEventsAsync(int count, CancellationToken cancellationToken)
        {
            return window.WaitAsync(() => window.BottomPanel.Events.Rows.Count == count && window.BottomTable.FindVisible<DataGridRow>().Select(row => row.DataContext).OfType<EventRow>().All(row => !row.IsUnread), cancellationToken);
        }

        public void ClickTableRow(object item, int count = 1)
        {
            var point = window.GetBounds(window.FindTableRow(item)).Center;

            for (var click = 0; click < count; click++)
            {
                window.MouseDown(point, MouseButton.Left);
                window.MouseUp(point, MouseButton.Left);
            }

            ConnectedDesktop.RunJobs();
        }

        public DataGridRow FindTableRow(object item)
        {
            return window.BottomTable.GetVisualDescendants().OfType<DataGridRow>().Single(row => row.IsVisible && row.DataContext == item);
        }
    }
}
