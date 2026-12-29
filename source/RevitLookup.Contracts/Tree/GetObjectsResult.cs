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
///     Represents the objects of a branch and of the branches in it.
/// </summary>
public sealed record GetObjectsResult
{
    /// <summary>
    ///     Gets or initializes the identifiers of the objects in the order of the tree.
    /// </summary>
    public required IReadOnlyList<string> ObjectIds { get; init; }

    /// <summary>
    ///     Gets or initializes the branches directly below the requested one.
    /// </summary>
    /// <remarks><see cref="ObjectIds" /> starts with the objects of these branches in the same order.</remarks>
    public required IReadOnlyList<ObjectGroup> Groups { get; init; }
}
