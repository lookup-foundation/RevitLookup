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

namespace RevitLookup.Backend.Tree;

/// <summary>
///     Represents the elements that <see cref="ElementIndex{TDocument}" /> groups.
/// </summary>
/// <param name="Grouping">The property of the first level.</param>
/// <param name="ViewId">The ID of the view that shows the elements, or <see langword="null" /> for all elements of the document.</param>
internal readonly record struct GroupScope(TreeGrouping Grouping, long? ViewId = null)
{
    /// <summary>
    ///     Gets the scope of all elements in the groups of their categories.
    /// </summary>
    public static GroupScope Categories => new(TreeGrouping.Category);
}
