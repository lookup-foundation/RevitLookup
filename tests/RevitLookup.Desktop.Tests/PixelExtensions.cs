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

using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace RevitLookup.Desktop.Tests;

/// <summary>
///     Contains extension members to read the pixels of a <see cref="Control" /> and a <see cref="Bitmap" />.
/// </summary>
internal static class PixelExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="Control" />.
    /// </summary>
    /// <param name="control">The control outside a window.</param>
    extension(Control control)
    {
        /// <summary>
        ///     Draws the control and reads its pixels.
        /// </summary>
        /// <param name="size">The size of the control.</param>
        /// <returns>The colors of the rows from top to bottom.</returns>
        public Color[] ReadPixels(PixelSize size)
        {
            control.Measure(size.ToSize(1));
            control.Arrange(new Rect(size.ToSize(1)));

            using var bitmap = new RenderTargetBitmap(size);
            bitmap.Render(control);

            return bitmap.ReadPixels();
        }
    }

    /// <summary>
    ///     Defines extensions for <see cref="Bitmap" />.
    /// </summary>
    /// <param name="bitmap">The image.</param>
    extension(Bitmap bitmap)
    {
        /// <summary>
        ///     Reads the pixels.
        /// </summary>
        /// <returns>The colors of the rows from top to bottom.</returns>
        public Color[] ReadPixels()
        {
            var size = bitmap.PixelSize;
            var pixels = new int[size.Width * size.Height];
            var handle = GCHandle.Alloc(pixels, GCHandleType.Pinned);

            try
            {
                bitmap.CopyPixels(new PixelRect(size), handle.AddrOfPinnedObject(), pixels.Length * sizeof(int), size.Width * sizeof(int));
            }
            finally
            {
                handle.Free();
            }

            var isRedFirst = bitmap.Format == PixelFormats.Rgba8888;

            return
            [
                .. pixels.Select(pixel =>
                {
                    var color = Color.FromUInt32((uint)pixel);

                    return isRedFirst ? Color.FromArgb(color.A, color.B, color.G, color.R) : color;
                })
            ];
        }
    }
}
