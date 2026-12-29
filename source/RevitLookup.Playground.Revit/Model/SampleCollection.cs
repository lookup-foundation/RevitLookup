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

namespace RevitLookup.Playground.Revit.Model;

/// <summary>
///     Represents a collection that a member of the sample returns.
/// </summary>
/// <param name="ItemCount">The number of the items.</param>
/// <param name="GetItems">The function that creates the items when a client opens the collection.</param>
internal sealed record SampleCollection(int ItemCount, Func<IEnumerable<SampleObject>> GetItems)
{
    /// <summary>
    ///     Gets or initializes the plural noun after the number of the items.
    /// </summary>
    /// <value>Defaults to <c>items</c>.</value>
    public string Unit { get; init; } = "items";

    /// <summary>
    ///     Gets the number of the items with its unit.
    /// </summary>
    public string Text => ItemCount == 1 ? $"1 {Unit[..^1]}" : $"{ItemCount} {Unit}";
}
