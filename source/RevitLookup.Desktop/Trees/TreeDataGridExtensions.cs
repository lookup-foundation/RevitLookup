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
using Avalonia.Input;

namespace RevitLookup.Desktop.Trees;

using TreeDataGrid = global::TreeDataGrid.Controls.A.TreeDataGrid;

/// <summary>
///     Contains extension members for <see cref="TreeDataGrid" /> to move the focus.
/// </summary>
internal static class TreeDataGridExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="TreeDataGrid" />.
    /// </summary>
    /// <param name="tree">The tree.</param>
    extension(TreeDataGrid tree)
    {
        /// <summary>
        ///     Moves the focus to a row, or to the tree if the row isn't completely visible.
        /// </summary>
        /// <param name="rowIndex">The index of the row among the rows of the expanded branches, or <see langword="null" /> to focus the tree.</param>
        /// <remarks>The focus of a partly visible row or of a row under the parents at the top of the tree scrolls the tree.</remarks>
        public void FocusRow(int? rowIndex)
        {
            if (rowIndex is { } row && tree.TryGetCell(columnIndex: 0, row) is { } cell && tree.IsCompletelyVisible(cell))
            {
                cell.Focus(NavigationMethod.Directional);
            }
            else
            {
                tree.Focus();
            }
        }

        private bool IsCompletelyVisible(Control cell)
        {
            return tree is { Scroll: ScrollViewer scrollViewer, RowsPresenter: { } rows }
                   && cell.TranslatePoint(default, scrollViewer) is { Y: >= 0 } position
                   && position.Y + cell.Bounds.Height <= scrollViewer.Viewport.Height
                   && (rows.Clip is not { Bounds: var visibleRows } || cell.TranslatePoint(default, rows) is { } rowPosition && rowPosition.Y >= visibleRows.Y);
        }
    }
}
