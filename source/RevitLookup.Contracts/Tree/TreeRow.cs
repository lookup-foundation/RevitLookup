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

namespace RevitLookup.Contracts.Tree;

/// <summary>
///     Represents a row of the tree.
/// </summary>
public sealed record TreeRow
{
    /// <summary>
    ///     Gets or initializes the identifier of the row, which is valid until the connection closes.
    /// </summary>
    public required string RowId { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the row.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the text that distinguishes the row from its neighbors.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    ///     Gets or initializes the identifier of the object that the row opens, or <see langword="null" /> if the row only groups other rows.
    /// </summary>
    public string? ObjectId { get; init; }

    /// <summary>
    ///     Gets or initializes the identifier of the document that the row represents, or <see langword="null" /> if the row isn't a document.
    /// </summary>
    public string? DocumentId { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the row has children.
    /// </summary>
    public required bool HasChildren { get; init; }

    /// <summary>
    ///     Gets or initializes the number of children, or <see langword="null" /> if the count requires a pass over the elements of a document.
    /// </summary>
    /// <remarks>The response with the children contains the number in <see cref="TreeRows.TotalCount" />.</remarks>
    public int? ChildCount { get; init; }
}
