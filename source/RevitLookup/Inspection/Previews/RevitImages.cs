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

using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using RevitLookup.Contracts.Inspection.Previews;
using PixelFormat = System.Drawing.Imaging.PixelFormat;
using Point = System.Drawing.Point;
using Rectangle = System.Drawing.Rectangle;

namespace RevitLookup.Inspection.Previews;

/// <summary>
///     Reads the pixels of the images that Revit returns.
/// </summary>
/// <remarks>Only the Revit thread calls the methods, because it owns the images of the ribbon.</remarks>
internal static class RevitImages
{
    /// <summary>
    ///     Returns the size of an image.
    /// </summary>
    /// <param name="value">The object.</param>
    /// <returns>The numbers of pixels, or <see langword="null" /> if the object isn't an image.</returns>
    public static (int Width, int Height)? GetSize(object value)
    {
        return value switch
        {
            Image image => (image.Width, image.Height),
            BitmapSource bitmap => (bitmap.PixelWidth, bitmap.PixelHeight),
            _ => null
        };
    }

    /// <summary>
    ///     Converts an image to a file of the format PNG.
    /// </summary>
    /// <param name="image">The image of WPF or of <c>System.Drawing</c>.</param>
    /// <param name="maxWidth">The maximum number of pixels in a row, or <see langword="null" /> for the width of the image.</param>
    /// <param name="maxHeight">The maximum number of rows, or <see langword="null" /> for the height of the image.</param>
    /// <returns>The pixels with the proportions of the image.</returns>
    public static ImagePreview CreatePreview(object image, int? maxWidth, int? maxHeight)
    {
        var bitmap = image as BitmapSource ?? Convert((Image)image);
        double width = bitmap.PixelWidth;
        double height = bitmap.PixelHeight;
        var scale = Math.Min((maxWidth ?? width) / width, (maxHeight ?? height) / height);

        if (scale < 1)
        {
            // The result has at least one pixel in each direction
            bitmap = new TransformedBitmap(bitmap, new ScaleTransform(Math.Max(scale, 1 / width), Math.Max(scale, 1 / height)));
        }

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));

        using var stream = new MemoryStream();
        encoder.Save(stream);

        return new ImagePreview { MediaType = "image/png", Content = stream.ToArray() };
    }

    private static BitmapSource Convert(Image image)
    {
        using var copy = image is Bitmap ? null : new Bitmap(image);
        var bitmap = copy ?? (Bitmap)image;
        var data = bitmap.LockBits(new Rectangle(Point.Empty, bitmap.Size), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);

        try
        {
            return BitmapSource.Create(data.Width, data.Height, bitmap.HorizontalResolution, bitmap.VerticalResolution, PixelFormats.Bgra32, palette: null, data.Scan0, data.Stride * data.Height, data.Stride);
        }
        finally
        {
            bitmap.UnlockBits(data);
        }
    }
}
