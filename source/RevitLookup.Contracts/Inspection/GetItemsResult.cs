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

namespace RevitLookup.Contracts.Inspection;

/// <summary>
///     Represents the elements of a collection.
/// </summary>
public sealed record GetItemsResult
{
    /// <summary>
    ///     Gets or initializes the identifiers of all elements in the order of the collection.
    /// </summary>
    public required IReadOnlyList<string> ObjectIds { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the elements are variants: the values of one member for several arguments.
    /// </summary>
    public required bool AreVariants { get; init; }
}
