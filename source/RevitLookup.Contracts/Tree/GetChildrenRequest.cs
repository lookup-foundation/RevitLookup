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
///     Represents a request for the children of a branch.
/// </summary>
public sealed record GetChildrenRequest
{
    /// <summary>
    ///     Gets or initializes the <see cref="TreeRow.RowId" /> of the branch.
    /// </summary>
    public required string RowId { get; init; }

    /// <summary>
    ///     Gets or initializes the number of children before the requested part.
    /// </summary>
    public required int Skip { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum number of children in the response.
    /// </summary>
    public required int Take { get; init; }
}
