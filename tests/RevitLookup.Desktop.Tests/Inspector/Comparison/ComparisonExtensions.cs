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
using Avalonia.Headless;
using Avalonia.Input;
using RevitLookup.Desktop.Inspector.Comparison;
using RevitLookup.Desktop.Inspector.Comparison.Charts;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Comparison.Table.Columns;
using RevitLookup.Desktop.Tests.Explorer;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Tests.Inspector.Comparison;

/// <summary>
///     Provides extension methods for tests that compare objects.
/// </summary>
internal static class ComparisonExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="LookupWindow" />.
    /// </summary>
    /// <param name="window">The visible window.</param>
    extension(LookupWindow window)
    {
        /// <summary>
        ///     Gets the open set.
        /// </summary>
        public ComparisonStep Comparison => (ComparisonStep)window.Inspector.CurrentStep!;

        /// <summary>
        ///     Gets the table of the open set.
        /// </summary>
        public DataGrid ObjectTable => window.FindVisible<ObjectTableView>().Single().FindVisible<DataGrid>().Single();

        /// <summary>
        ///     Waits until the window shows all values of a set.
        /// </summary>
        /// <param name="objectCount">The number of the objects in the set.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task WaitForSetAsync(int objectCount, CancellationToken cancellationToken)
        {
            await window.WaitAsync(() => window is { IsReplacing: false, Inspector.CurrentStep: ComparisonStep { IsReading: false, Rows.Count: > 0 } step } && step.Comparison.ReadCount == objectCount, cancellationToken);
            ConnectedDesktop.RunJobs();
        }

        /// <summary>
        ///     Opens all objects of a branch of the tree.
        /// </summary>
        /// <param name="name">The name of the visible row.</param>
        /// <param name="objectCount">The number of the objects in the branch.</param>
        /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
        /// <returns>A task that represents the asynchronous operation.</returns>
        public async Task OpenBranchAsync(string name, int objectCount, CancellationToken cancellationToken)
        {
            await window.WaitForRowsAsync(cancellationToken);
            await window.WaitAsync(() => window.FindRows().Any(row => row.Name == name), cancellationToken);
            window.Click(window.FindRow(name));
            await window.WaitForSetAsync(objectCount, cancellationToken);
        }

        /// <summary>
        ///     Finds the texts of a visible row of the list.
        /// </summary>
        /// <param name="name">The name of the member.</param>
        /// <returns>The texts from the left to the right.</returns>
        public IReadOnlyList<string> GetRowTexts(string name)
        {
            return [.. window.FindListRow(name).FindVisible<TextBlock>().Select(text => text.VisibleText ?? string.Empty)];
        }

        /// <summary>
        ///     Finds a member of the open set in the list.
        /// </summary>
        /// <param name="name">The name of the member.</param>
        /// <returns>The row.</returns>
        public ComparedMemberRow GetComparedMemberRow(string name)
        {
            return window.Comparison.Rows.OfType<ComparedMemberRow>().First(row => row.Name == name);
        }

        /// <summary>
        ///     Shows a column of the table and finds its header.
        /// </summary>
        /// <param name="name">The name of the member.</param>
        /// <returns>The content of the header.</returns>
        public ColumnHeaderView ShowColumn(string name)
        {
            var column = window.ObjectTable.Columns.OfType<MemberColumn>().First(column => column.Member.Name == name);
            window.ObjectTable.ScrollIntoView(item: null, column);
            ConnectedDesktop.RunJobs();

            return window.FindVisible<ColumnHeaderView>().First(header => header.DataContext == column.Member);
        }

        /// <summary>
        ///     Finds the visible cells of a column.
        /// </summary>
        /// <param name="name">The name of the member.</param>
        /// <returns>The cells from the top to the bottom.</returns>
        public IReadOnlyList<ComparedCell> GetCells(string name)
        {
            return [.. window.ObjectTable.FindVisible<ComparedCell>().Where(cell => cell.Member.Name == name).OrderBy(cell => window.GetBounds(cell).Y)];
        }

        /// <summary>
        ///     Clicks a cell beside the link to its value.
        /// </summary>
        /// <param name="cell">The cell.</param>
        public void ClickOutsideLink(ComparedCell cell)
        {
            var point = window.GetBounds(cell).Position + new Point(4, 4);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            ConnectedDesktop.RunJobs();
        }

        /// <summary>
        ///     Moves the pointer over a cell of the column that the table added last.
        /// </summary>
        /// <returns>The cell.</returns>
        public ComparedCell MoveToLastColumn()
        {
            var column = (MemberColumn)window.ObjectTable.Columns[^1];
            window.ObjectTable.ScrollIntoView(item: null, column);
            ConnectedDesktop.RunJobs();
            var cell = window.ObjectTable.FindVisible<ComparedCell>().Where(cell => cell.Member == column.Member).OrderBy(cell => window.GetBounds(cell).Y).ElementAt(1);
            window.MouseMove(window.GetBounds(cell).Center);
            ConnectedDesktop.RunJobs();

            return cell;
        }

        /// <summary>
        ///     Scrolls to a card of the charts and finds it.
        /// </summary>
        /// <param name="name">The title.</param>
        /// <returns>The card.</returns>
        public ChartCardView FindCard(string name)
        {
            var lines = window.FindVisible<ItemsControl>().First(static control => control.Name is "Lines");
            lines.ScrollIntoView(lines.Items.OfType<ChartLine>().First(line => line.Cards.Any(card => card.Name == name)));
            ConnectedDesktop.RunJobs();

            return window.FindVisible<ChartCardView>().First(view => view.DataContext is ChartCard card && card.Name == name);
        }

        /// <summary>
        ///     Clicks a point of a chart.
        /// </summary>
        /// <param name="chart">The chart.</param>
        /// <param name="horizontalPart">The part of the width at the left of the point.</param>
        /// <param name="verticalPart">The part of the height above the point.</param>
        public void Click(DistributionChart chart, double horizontalPart, double verticalPart)
        {
            var bounds = window.GetBounds(chart);
            var point = bounds.Position + new Point(bounds.Width * horizontalPart, bounds.Height * verticalPart);
            window.MouseMove(point);
            window.MouseDown(point, MouseButton.Left);
            window.MouseUp(point, MouseButton.Left);
            ConnectedDesktop.RunJobs();
        }
    }
}
