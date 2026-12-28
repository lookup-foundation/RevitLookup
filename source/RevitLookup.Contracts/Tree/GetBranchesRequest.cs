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
///     Represents a request for the places of objects in the tree.
/// </summary>
public sealed record GetBranchesRequest
{
    /// <summary>
    ///     Gets or initializes the identifiers of the objects.
    /// </summary>
    public required IReadOnlyList<string> ObjectIds { get; init; }

    /// <summary>
    ///     Gets or initializes the property that groups the elements.
    /// </summary>
    public required TreeGrouping Grouping { get; init; }
}
