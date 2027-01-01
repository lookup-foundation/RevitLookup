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

using RevitLookup.Contracts.Tree;

namespace RevitLookup.Desktop.Explorer.Rows;

/// <summary>
///     Represents the search, the grouping, and the documents whose rows the tree shows.
/// </summary>
internal sealed record TreeContent
{
    /// <summary>
    ///     Gets or initializes the text of the search, or an empty text for the whole tree.
    /// </summary>
    public string SearchText { get; init; } = string.Empty;

    /// <summary>
    ///     Gets or initializes the property that groups the elements.
    /// </summary>
    public TreeGrouping Grouping { get; init; }

    /// <summary>
    ///     Gets or initializes the identifiers of the open documents.
    /// </summary>
    public IReadOnlyList<string> DocumentIds { get; init; } = [];

    /// <summary>
    ///     Gets a value indicating whether the rows are the result of a search.
    /// </summary>
    public bool IsSearch => SearchText.Length > 0;
}
