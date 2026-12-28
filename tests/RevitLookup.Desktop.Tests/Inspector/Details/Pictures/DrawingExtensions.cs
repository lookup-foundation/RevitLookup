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
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using RevitLookup.Desktop.Inspector.Details.Pictures;

namespace RevitLookup.Desktop.Tests.Inspector.Details.Pictures;

/// <summary>
///     Contains extension members to read the pixels of a <see cref="PictureDrawing" />.
/// </summary>
internal static class DrawingExtensions
{
    /// <summary>
    ///     Defines extensions for <see cref="PictureDrawing" />.
    /// </summary>
    /// <param name="drawing">The drawing outside a window.</param>
    extension(PictureDrawing drawing)
    {
        /// <summary>
        ///     Draws the picture and reads its pixels.
        /// </summary>
        /// <param name="size">The size of the drawing.</param>
        /// <returns>The colors of the rows from top to bottom.</returns>
        public Color[] ReadPixels(PixelSize size)
        {
            drawing.Measure(size.ToSize(1));
            drawing.Arrange(new Rect(size.ToSize(1)));

            using var bitmap = new RenderTargetBitmap(size);
            bitmap.Render(drawing);

            return bitmap.ReadPixels();
        }

        /// <summary>
        ///     Draws the picture and counts its separate shapes.
        /// </summary>
        /// <param name="size">The size of the drawing.</param>
        /// <returns>The number of the groups of adjacent pixels.</returns>
        public int CountRegions(PixelSize size)
        {
            var colors = drawing.ReadPixels(size);
            var pixels = Enumerable.Range(0, colors.Length).Where(index => colors[index].A > 0).Select(index => (X: index % size.Width, Y: index / size.Width)).ToHashSet();
            var regionCount = 0;

            while (pixels.Count > 0)
            {
                var region = new Stack<(int X, int Y)>([pixels.First()]);
                regionCount++;

                while (region.TryPop(out var pixel))
                {
                    if (!pixels.Remove(pixel))
                    {
                        continue;
                    }

                    for (var x = pixel.X - 1; x <= pixel.X + 1; x++)
                    {
                        for (var y = pixel.Y - 1; y <= pixel.Y + 1; y++)
                        {
                            region.Push((x, y));
                        }
                    }
                }
            }

            return regionCount;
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
