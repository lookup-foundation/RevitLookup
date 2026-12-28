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
///     Represents the place of an object in the tree.
/// </summary>
public sealed record ObjectBranch
{
    /// <summary>
    ///     Gets or initializes the rows from the first level to the row of the object.
    /// </summary>
    /// <remarks>
    ///     <para>If the object has no row, the last row is the element or the document that the object belongs to.</para>
    ///     <para>For an object of a linked document, the last row is the link. For an element type in a grouping by category or level, it is the first group with the elements of this type.</para>
    ///     <para>If the tree contains no such row, or if the model doesn't contain the object, the list is empty.</para>
    /// </remarks>
    public required IReadOnlyList<BranchRow> Rows { get; init; }
}
