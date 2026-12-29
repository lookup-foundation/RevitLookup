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

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Defines a contract that represents the island with a tree.
/// </summary>
internal interface ITreeView
{
    /// <summary>
    ///     Moves the focus to the first selected row, or to the first row of the tree.
    /// </summary>
    void FocusRow();

    /// <summary>
    ///     Moves the focus to the tree at its scroll position.
    /// </summary>
    /// <remarks>The arrow keys continue from the selected row, even if it is outside the visible rows.</remarks>
    void FocusTree();
}
