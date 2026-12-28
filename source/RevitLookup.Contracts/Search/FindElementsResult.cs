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

using RevitLookup.Contracts.Inspection;

namespace RevitLookup.Contracts.Search;

/// <summary>
///     Represents a part of the elements that meet the conditions.
/// </summary>
public sealed record FindElementsResult
{
    /// <summary>
    ///     Gets or initializes the elements of this part.
    /// </summary>
    public required IReadOnlyList<InspectedObject> Objects { get; init; }

    /// <summary>
    ///     Gets or initializes the number of elements before this part.
    /// </summary>
    public required int Skip { get; init; }

    /// <summary>
    ///     Gets or initializes the number of elements in all parts.
    /// </summary>
    public required int TotalCount { get; init; }
}
