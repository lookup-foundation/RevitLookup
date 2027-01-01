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
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Cli.Inspection;

/// <summary>
///     Represents the value at a path.
/// </summary>
/// <param name="Path">The path that the person requested.</param>
/// <param name="ObjectId">The identifier of the object, or <see langword="null" /> if the value is neither an object nor a collection.</param>
/// <param name="Value">The value, or <see langword="null" /> if the path selects an object without a member, for example an element.</param>
internal sealed record PathValue(string Path, string? ObjectId, InspectedValue? Value)
{
    /// <summary>
    ///     Gets or initializes the object that a path opens without a member, for example an element, or <see langword="null" /> for another value.
    /// </summary>
    public InspectedObject? Object { get; init; }

    /// <summary>
    ///     Gets or initializes the first items of a collection that a path opens without a member, for example <c>Selection</c>, or <see langword="null" /> for another value.
    /// </summary>
    public IReadOnlyList<InspectedObject>? Items { get; init; }
}
