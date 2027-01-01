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
using Microsoft.Extensions.Time.Testing;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Desktop.Inspector.Members;
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Windows;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Desktop.Tests.Inspector;

/// <summary>
///     Contains extension members for <see cref="LookupWindow" /> and <see cref="ConnectedDesktop" /> to use the list of the visible section as a person.
/// </summary>
internal static class InspectorExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="LookupWindow" />.
    /// </summary>
    /// <param name="window">The visible window.</param>
    extension(LookupWindow window)
    {
        /// <summary>
        ///     Gets the object that the section shows, or <see langword="null" /> if it shows several objects, none, or the previous one.
        /// </summary>
        public InspectedObject? OpenedObject => !window.IsReplacing && window.ViewModel.Explorer!.ObjectPath.SelectedObjects is [var openedObject] ? openedObject : null;

        /// <summary>
        ///     Gets a value indicating whether the list shows the previous object while Revit reads the next one.
        /// </summary>
        public bool IsReplacing => !ReferenceEquals(window.Inspector.RequestedPath, window.Inspector.Path);

        /// <summary>
        ///     Gets the members of the open object in the order of the list.
        /// </summary>
        public IReadOnlyList<MemberRow> Members => window.Inspector.CurrentStep?.Rows.OfType<MemberRow>().ToArray() ?? [];

        /// <summary>
        ///     Gets the list of the members or the items.
        /// </summary>
        public ListBox RowList => window.FindVisible<RowListView>().Single().FindVisible<ListBox>().Single();

        /// <summary>
        ///     Gets the rows on the screen, or an empty list before the window shows them.
        /// </summary>
        public IReadOnlyList<InspectorRow> VisibleRows
        {
            get
            {
                if (!window.FindVisible<RowListView>().Any())
                {
                    return [];
                }

                var panel = (VirtualizingStackPanel)window.RowList.ItemsPanelRoot!;

                return panel.FirstRealizedIndex < 0 ? [] : window.Inspector.CurrentStep!.Rows.Take(panel.FirstRealizedIndex..(panel.LastRealizedIndex + 1)).ToArray();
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
        ///     Finds the row of the list. If the row is outside the screen, the list scrolls to it.
        /// </summary>
        /// <param name="name">The name in the row.</param>
        /// <returns>The container of the row.</returns>
        public ListBoxItem FindListRow(string name)
        {
            window.RowList.ScrollIntoView(window.Inspector.CurrentStep!.Rows.First(row => row.Name == name));
            ConnectedDesktop.RunJobs();

            return window.RowList.FindVisible<ListBoxItem>().First(item => item.Content is InspectorRow row && row.Name == name);
        }

        /// <summary>
        ///     Finds the header of the group that covers the rows at the top of the list.
        /// </summary>
        /// <returns>The container of the header, or <see langword="null" /> if each visible header is in its own place.</returns>
        public ListBoxItem? FindStickyHeader()
        {
            return window.RowList.FindVisible<ListBoxItem>().SingleOrDefault(row => !window.IsInOwnPlace(row));
        }

        /// <summary>
        ///     Finds the rows whose text a person can read.
        /// </summary>
        /// <returns>The rows from the top to the bottom. The list excludes the rows under the header at the top.</returns>
        public IReadOnlyList<InspectorRow> FindReadableRows()
        {
            var list = window.GetBounds(window.RowList);
            var top = window.FindStickyHeader() is { } header ? window.GetBounds(header).Bottom : list.Top;

            return window.RowList.FindVisible<ListBoxItem>()
                .Where(window.IsInOwnPlace)
                .Select(row => (Row: (InspectorRow)row.Content!, window.GetBounds(row).Center.Y))
                .Where(row => row.Y >= top && row.Y < list.Bottom)
                .OrderBy(static row => row.Y)
                .Select(static row => row.Row)
                .ToArray();
        }

        private bool IsInOwnPlace(ListBoxItem row)
        {
            return window.RowList.ContainerFromIndex(window.RowList.IndexFromContainer(row)) == row;
        }

        /// <summary>
        ///     Clicks the center of a control.
        /// </summary>
        /// <param name="control">The control.</param>
        /// <param name="modifiers">The modifiers.</param>
        public void Click(Control control, RawInputModifiers modifiers = RawInputModifiers.None)
        {
            var point = window.GetBounds(control).Center;
            window.MouseDown(point, MouseButton.Left, modifiers);
            window.MouseUp(point, MouseButton.Left, modifiers);
            ConnectedDesktop.RunJobs();
        }

        /// <summary>
        ///     Selects a row and gives it the keyboard focus.
        /// </summary>
        /// <param name="name">The name in the row.</param>
        public void Select(string name)
        {
            var row = window.FindListRow(name);
            window.Inspector.CurrentStep!.SelectedRow = (InspectorRow)row.Content!;
            row.Focus();
            ConnectedDesktop.RunJobs();
        }

        /// <summary>
        ///     Waits until Revit returns all values of the open object.
        /// </summary>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public Task WaitForMembersAsync(CancellationToken cancellationToken)
        {
            return window.WaitAsync(() => window is { IsReplacing: false, Members: { Count: > 0 } members } && members.All(member => !member.IsUnread) && window.OpenedObject?.ObjectId == window.Inspector.ObjectIds[0], cancellationToken);
        }

        /// <summary>
        ///     Waits until the status bar, the profiler, and the exceptions contain all values of the open object.
        /// </summary>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        /// <remarks>The last update can follow the last value after <see cref="ContentDelays.Replacement" />.</remarks>
        public async Task WaitForSummaryAsync(CancellationToken cancellationToken)
        {
            await window.WaitForMembersAsync(cancellationToken);
            await window.WaitAsync(() => window.Inspector.CurrentStep!.Status.StartsWith($"{window.Members.Count(member => member.Member.ComputationMilliseconds is not null)} evaluated, ", StringComparison.Ordinal), cancellationToken);
        }

        /// <summary>
        ///     Opens the parameters of the open element and waits for their values.
        /// </summary>
        /// <param name="name">The member that returns the parameters.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task OpenParametersAsync(CancellationToken cancellationToken, string name = "Parameters")
        {
            await window.WaitForMembersAsync(cancellationToken);
            window.GetMember(name).OpenCommand.Execute(null);
            await window.WaitAsync(() => window.Inspector.CurrentStep is MembersStep { HasKinds: false }, cancellationToken);
            await window.WaitForMembersAsync(cancellationToken);
        }
    }

    /// <summary>
    ///     Defines extensions for <see cref="ConnectedDesktop" />.
    /// </summary>
    /// <param name="desktop">The window process with the emulated Revit.</param>
    extension(ConnectedDesktop desktop)
    {
        /// <summary>
        ///     Gets the walls of the active document.
        /// </summary>
        public IReadOnlyList<SampleElement> Walls => desktop.Addin.Revit.Session.ActiveDocument!.GetElements("Walls");

        /// <summary>
        ///     Records a fast reading of each member of the open object.
        /// </summary>
        /// <param name="window">The window with the object.</param>
        /// <remarks>
        ///     LookupEngine measures a member by the clock of the computer.
        ///     The first call of a member can take longer than <see cref="ObjectReader.TimeSlice" />, and the window reads this member of the next object after all others.
        /// </remarks>
        public void RecordFastReadings(LookupWindow window)
        {
            var memberTimes = desktop.GetService<MemberTimes>();

            foreach (var member in window.Members)
            {
                memberTimes.Record(member.Key, milliseconds: 0);
            }
        }

        /// <summary>
        ///     Advances the clock until the list and the details of the next object are complete.
        /// </summary>
        /// <param name="window">The window that opens the object.</param>
        /// <param name="timeProvider">The clock of the window and the emulated Revit.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        /// <remarks>The window measures the time of a response with the same clock, therefore one step of the clock is one response of the emulated Revit.</remarks>
        public async Task WaitForNextObjectAsync(LookupWindow window, FakeTimeProvider timeProvider, CancellationToken cancellationToken)
        {
            var step = new[] { desktop.Addin.Revit.Settings.Delay, DirectRequests.Current?.Duration ?? TimeSpan.Zero, ContentDelays.Replacement / 30 }.Max();
            await window.WaitAsync(() =>
            {
                timeProvider.Advance(step);

                return window is { IsReplacing: false, Inspector: { CurrentStep.CanCancel: false, Details.ReadCommand.IsRunning: false } };
            }, cancellationToken);

            ConnectedDesktop.RunJobs();
        }
    }
}
