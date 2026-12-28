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

namespace RevitLookup.Contracts.Editing;

/// <summary>
///     Represents a completed deletion.
/// </summary>
public sealed record DeleteElementsResult
{
    /// <summary>
    ///     Gets or initializes the number of deleted elements, which includes the elements that depend on the requested ones.
    /// </summary>
    public required int DeletedCount { get; init; }

    /// <summary>
    ///     Gets or initializes the warnings of Revit.
    /// </summary>
    public required IReadOnlyList<string> Warnings { get; init; }
}
