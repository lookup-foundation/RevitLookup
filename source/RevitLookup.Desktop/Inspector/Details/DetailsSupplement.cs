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
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Represents the data of the pane that the list doesn't contain.
/// </summary>
internal sealed record DetailsSupplement
{
    /// <summary>
    ///     Gets the supplement of a request that failed.
    /// </summary>
    public static DetailsSupplement Empty { get; } = new();

    /// <summary>
    ///     Gets the description of the object, the collection, or the value of the member, or <see langword="null" />.
    /// </summary>
    public InspectedObject? Object { get; init; }

    /// <summary>
    ///     Gets the data of the picture, or <see langword="null" /> if the object has none.
    /// </summary>
    public ObjectPreview? Preview { get; init; }

    /// <summary>
    ///     Gets the number of the member or the item as a length, an area, a volume, and an angle, or <see langword="null" /> for another value.
    /// </summary>
    public ConvertNumberResult? Conversions { get; init; }

    /// <summary>
    ///     Gets the full text of the value, or <see langword="null" /> if the list contains it.
    /// </summary>
    public string? Text { get; init; }
}
