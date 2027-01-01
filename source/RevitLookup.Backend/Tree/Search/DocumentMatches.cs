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

namespace RevitLookup.Backend.Tree.Search;

/// <summary>
///     Represents everything that a search found in one document.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="Index">The index of the document.</param>
internal sealed record DocumentMatches<TDocument>(ElementIndex<TDocument> Index) where TDocument : class
{
    /// <summary>
    ///     Gets or initializes the categories.
    /// </summary>
    public required IReadOnlyList<ElementBranch> Categories { get; init; }

    /// <summary>
    ///     Gets or initializes the elements in the order of their IDs.
    /// </summary>
    public required IReadOnlyList<ElementEntry> Elements { get; init; }

    /// <summary>
    ///     Gets or initializes the element types in the order of their IDs.
    /// </summary>
    public required IReadOnlyList<ElementEntry> ElementTypes { get; init; }

    /// <summary>
    ///     Gets a value indicating whether the document has no match.
    /// </summary>
    public bool IsEmpty => Categories.Count == 0 && Elements.Count == 0 && ElementTypes.Count == 0;

    /// <summary>
    ///     Gets the number of the rows. All element types are in one row.
    /// </summary>
    public int RowCount => Categories.Count + Elements.Count + (ElementTypes.Count > 0 ? 1 : 0);
}
