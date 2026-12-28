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

using System.Globalization;
using LookupFoundation.UI.Avalonia.Inspection;

namespace RevitLookup.Desktop.Inspector.Values;

/// <summary>
///     Represents the size of an image in pixels.
/// </summary>
internal sealed record PictureValue : FormattedValue
{
    /// <summary>
    ///     Gets the number of pixels in a row.
    /// </summary>
    public required int Width { get; init; }

    /// <summary>
    ///     Gets the number of rows.
    /// </summary>
    public required int Height { get; init; }

    /// <inheritdoc />
    public override string Text => string.Create(CultureInfo.InvariantCulture, $"{Width} × {Height} px");
}
