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

namespace RevitLookup.Contracts.Inspection.Previews;

/// <summary>
///     Represents a request for the data of a drawing.
/// </summary>
public sealed record GetPreviewRequest
{
    /// <summary>
    ///     Gets or initializes the identifier of the object.
    /// </summary>
    public required string ObjectId { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum width of <see cref="ImagePreview" />, or <see langword="null" /> for the width of the image.
    /// </summary>
    public int? MaxWidthPixels { get; init; }

    /// <summary>
    ///     Gets or initializes the maximum height of <see cref="ImagePreview" />, or <see langword="null" /> for the height of the image.
    /// </summary>
    public int? MaxHeightPixels { get; init; }

    /// <summary>
    ///     Gets or initializes the units of the quantities.
    /// </summary>
    /// <value>
    ///     Defaults to <see cref="QuantityUnitSystem.Project" />.
    /// </value>
    public QuantityUnitSystem Units { get; init; }
}
