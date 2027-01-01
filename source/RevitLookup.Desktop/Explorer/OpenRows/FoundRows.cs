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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Explorer.Rows;

namespace RevitLookup.Desktop.Explorer.OpenRows;

/// <summary>
///     Represents the rows that mark the open objects.
/// </summary>
internal sealed record FoundRows
{
    /// <summary>
    ///     Gets or initializes the identifiers of the objects that the rows mark.
    /// </summary>
    /// <value>An empty list if no object of the path has a row.</value>
    public required IReadOnlyList<string> ObjectIds { get; init; }

    /// <summary>
    ///     Gets or initializes the rows.
    /// </summary>
    public required IReadOnlyList<FoundRow> Rows { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether another page of the tree can contain the row of an object.
    /// </summary>
    public bool HasMissingRows { get; init; }

    /// <summary>
    ///     Gets or initializes the pages that the tree requires before the selection of the rows.
    /// </summary>
    public required PendingPages Pages { get; init; }

    /// <summary>
    ///     Gets or initializes the grouping of the tree, or <see langword="null" /> for the result of a search.
    /// </summary>
    public required TreeGrouping? Grouping { get; init; }

    /// <summary>
    ///     Gets or initializes the element or the document that contains the open object, or <see langword="null" /> if the open object has its own row.
    /// </summary>
    public InspectedObject? Owner { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the control scrolls to the first row.
    /// </summary>
    public bool ShouldBringIntoView { get; init; }
}
