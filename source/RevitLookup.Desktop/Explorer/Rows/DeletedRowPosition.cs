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

namespace RevitLookup.Desktop.Explorer.Rows;

/// <summary>
///     Represents the position that a row had in the tree before its deletion.
/// </summary>
/// <param name="Path">The rows from the first level to the deleted one.</param>
/// <param name="Grouping">The grouping of the tree.</param>
/// <param name="SearchText">The text of the search, or an empty text for the whole tree.</param>
internal sealed record DeletedRowPosition(IReadOnlyList<RowPosition> Path, TreeGrouping Grouping, string SearchText);
