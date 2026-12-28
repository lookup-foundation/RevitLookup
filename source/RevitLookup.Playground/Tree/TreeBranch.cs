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

using RevitLookup.Playground.Model;

namespace RevitLookup.Playground.Tree;

/// <summary>
///     Represents a row that contains other rows.
/// </summary>
/// <param name="id">The names of the row and its parents, which no other row of the tree has.</param>
/// <param name="name">The name of the row.</param>
/// <param name="children">The branches and the objects.</param>
internal sealed class TreeBranch(string id, string name, IReadOnlyList<TreeChild> children)
{
    /// <summary>
    ///     Gets the names of the row and its parents, which no other row of the tree has.
    /// </summary>
    public string Id => id;

    /// <summary>
    ///     Gets the name of the row.
    /// </summary>
    public string Name => name;

    /// <summary>
    ///     Gets the branches and the objects.
    /// </summary>
    public IReadOnlyList<TreeChild> Children => children;

    /// <summary>
    ///     Gets or initializes the object that the row opens, or <see langword="null" /> if the row only groups other rows.
    /// </summary>
    public SampleObject? Item { get; init; }
}
