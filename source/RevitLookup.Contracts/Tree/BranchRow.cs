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
///     Represents the place of a row in its level.
/// </summary>
public sealed record BranchRow
{
    /// <summary>
    ///     Gets or initializes the number of rows before the row in its level.
    /// </summary>
    public required int Index { get; init; }

    /// <summary>
    ///     Gets or initializes the <see cref="TreeRow.RowId" /> of the row.
    /// </summary>
    public required string RowId { get; init; }
}
