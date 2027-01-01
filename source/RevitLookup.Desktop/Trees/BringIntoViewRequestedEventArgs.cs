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

namespace RevitLookup.Desktop.Trees;

/// <summary>
///     Represents the data of the request to scroll a tree to a row.
/// </summary>
/// <param name="rowIndex">The index of the row among the rows of the expanded branches.</param>
internal sealed class BringIntoViewRequestedEventArgs(int rowIndex) : EventArgs
{
    /// <summary>
    ///     Gets the index of the row among the rows of the expanded branches.
    /// </summary>
    public int RowIndex { get; } = rowIndex;
}
