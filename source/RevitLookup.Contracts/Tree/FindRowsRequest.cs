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
///     Represents a search in the tree.
/// </summary>
public sealed record FindRowsRequest
{
    /// <summary>
    ///     Gets or initializes the text that a person entered.
    /// </summary>
    /// <remarks>
    ///     <para>The text contains a part of a name, an ID, a unique ID, an IFC GUID, or the path of an object.</para>
    ///     <para>A comma, a semicolon, a tab, or a line break separates several names and identifiers. A space separates only IDs.</para>
    /// </remarks>
    public required string Text { get; init; }

    /// <summary>
    ///     Gets or initializes the number of matching rows before the requested part.
    /// </summary>
    public required int Skip { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum number of rows in the response.
    /// </summary>
    public required int Take { get; init; }
}
