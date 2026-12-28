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

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Represents the objects of one or several branches of the tree.
/// </summary>
internal sealed record ExplorerBranch
{
    /// <summary>
    ///     Gets the identifiers of the rows that a person selected.
    /// </summary>
    public required IReadOnlyList<string> RowIds { get; init; }

    /// <summary>
    ///     Gets the name of the branch, or <see langword="null" /> for several rows.
    /// </summary>
    public string? Name { get; init; }

    /// <summary>
    ///     Gets the identifiers of the objects in the order of the tree.
    /// </summary>
    public required IReadOnlyList<string> ObjectIds { get; init; }

    /// <summary>
    ///     Gets the branches that contain the first objects, in the order of the objects.
    /// </summary>
    public required IReadOnlyList<ObjectGroup> Groups { get; init; }
}
