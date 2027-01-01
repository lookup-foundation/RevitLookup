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

using CommunityToolkit.Mvvm.ComponentModel;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Desktop.Explorer.Rows;

/// <summary>
///     Represents a row of the tree.
/// </summary>
/// <param name="parent">The row above, or <see langword="null" /> for the row that contains the first level.</param>
/// <param name="index">The index of the row among all rows of its level.</param>
/// <remarks>A row has no content until its page loads.</remarks>
internal sealed class ExplorerRow(ExplorerRow? parent, int index) : ObservableObject
{
    private ExplorerRow[]? _children;

    /// <summary>
    ///     Gets the row above, or <see langword="null" /> for the row that contains the first level.
    /// </summary>
    public ExplorerRow? Parent { get; } = parent;

    /// <summary>
    ///     Gets or sets the index of the row among all rows of its level.
    /// </summary>
    public int Index { get; set; } = index;

    /// <summary>
    ///     Gets the content that Revit returned, or <see langword="null" /> until the page of the row loads.
    /// </summary>
    public TreeRow? Content { get; private set; }

    /// <summary>
    ///     Gets a value indicating whether the row has its content.
    /// </summary>
    public bool IsLoaded => Content is not null;

    /// <summary>
    ///     Gets or sets a value indicating whether the content was read before the last refresh.
    /// </summary>
    public bool IsOutdated { get; set; }

    /// <summary>
    ///     Gets the name of the row.
    /// </summary>
    public string? Name => Content?.Name;

    /// <summary>
    ///     Gets the text at the right of the row.
    /// </summary>
    public string? Description => Content?.Description;

    /// <summary>
    ///     Gets or sets the object of the row, or <see langword="null" /> until the window requests its description.
    /// </summary>
    public InspectedObject? Object { get; set; }

    /// <summary>
    ///     Gets the number of rows that Revit has in the next level, or <see langword="null" /> until a page of the level loads.
    /// </summary>
    public int? TotalCount { get; private set; }

    /// <summary>
    ///     Gets the rows of the next level.
    /// </summary>
    /// <remarks>Until the level loads, it has one row without content.</remarks>
    public ExplorerRow[] Children => _children ??= Parent is null || Content is { HasChildren: true } ? [new ExplorerRow(this, index: 0)] : [];

    /// <summary>
    ///     Sets the content that Revit returned.
    /// </summary>
    /// <param name="content">The content.</param>
    public void Load(TreeRow content)
    {
        if (content.ObjectId != Content?.ObjectId)
        {
            Object = null;
        }

        if (TotalCount is null or 0 || !content.HasChildren)
        {
            _children = null;
            TotalCount = null;
        }

        Content = content;
        IsOutdated = false;
        OnPropertyChanged(string.Empty);
    }

    /// <summary>
    ///     Replaces the rows of the next level.
    /// </summary>
    /// <param name="children">The rows, which are in the order of their indexes.</param>
    /// <param name="totalCount">The number of rows that Revit has in the level.</param>
    public void ReplaceChildren(ExplorerRow[] children, int totalCount)
    {
        _children = children;
        TotalCount = totalCount;
        OnPropertyChanged(nameof(Children));
    }

    /// <summary>
    ///     Removes the rows of the next level.
    /// </summary>
    public void Unload()
    {
        _children = null;
        TotalCount = null;
        OnPropertyChanged(nameof(Children));
    }
}
