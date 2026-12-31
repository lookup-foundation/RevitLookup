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

using System.Windows.Media.Imaging;
using RevitLookup.Contracts.Inspection.Previews;

namespace RevitLookup.Inspection.Previews;

/// <summary>
///     Reads the images.
/// </summary>
internal static class RevitImages
{
    /// <summary>
    ///     Returns the size of an image.
    /// </summary>
    /// <param name="value">The image.</param>
    /// <returns>The size in pixels, or <see langword="null" /> if the value is not an image.</returns>
    public static (int Width, int Height)? GetSize(object value)
    {
        return value is BitmapSource image ? (image.PixelWidth, image.PixelHeight) : null;
    }

    /// <summary>
    ///     Creates the picture of an image.
    /// </summary>
    /// <param name="image">The image.</param>
    /// <param name="maxWidth">The maximum width in pixels.</param>
    /// <param name="maxHeight">The maximum height in pixels.</param>
    /// <returns>The picture.</returns>
    public static ImagePreview CreatePreview(object image, int? maxWidth, int? maxHeight)
    {
        return ((BitmapSource)image).m_proxy.CreatePreview(maxWidth ?? int.MaxValue, maxHeight ?? int.MaxValue);
    }
}
