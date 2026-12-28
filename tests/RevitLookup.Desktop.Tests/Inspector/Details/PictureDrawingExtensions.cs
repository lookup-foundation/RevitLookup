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
using RevitLookup.Desktop.Inspector.Details.Pictures;

namespace RevitLookup.Desktop.Tests.Inspector.Details;

/// <summary>
///     Contains extension members for <see cref="PictureDrawing" /> to find the shapes of a drawing.
/// </summary>
internal static class PictureDrawingExtensions
{
    private const int BytesPerPixel = 4;
    private const int PixelsPerUnit = 4;
    private const double DotsPerInch = 96;

    /// <summary>
    ///     Defines extensions for <see cref="PictureDrawing" />.
    /// </summary>
    /// <param name="drawing">The visible drawing.</param>
    extension(PictureDrawing drawing)
    {
        /// <summary>
        ///     Counts the separate shapes that a brush draws.
        /// </summary>
        /// <param name="getBrush">The function that selects the brush.</param>
        /// <returns>The number of the groups of adjacent pixels.</returns>
        public int CountRegions(Func<PictureDrawing, IBrush?> getBrush)
        {
            var brush = getBrush(drawing);
            var pixels = new HashSet<(int X, int Y)>(drawing.GetPixels(brush));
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

        private IEnumerable<(int X, int Y)> GetPixels(IBrush? brush)
        {
            var (accentBrush, lineBrush, labelBrush) = (drawing.AccentBrush, drawing.LineBrush, drawing.LabelBrush);
            drawing.AccentBrush = accentBrush == brush ? Brushes.Black : null;
            drawing.LineBrush = lineBrush == brush ? Brushes.Black : null;
            drawing.LabelBrush = null;

            var size = PixelSize.FromSize(drawing.Bounds.Size, PixelsPerUnit);
            var bytes = new byte[size.Width * size.Height * BytesPerPixel];

            using (var bitmap = new RenderTargetBitmap(size, new Vector(DotsPerInch, DotsPerInch) * PixelsPerUnit))
            {
                bitmap.Render(drawing);
                var handle = GCHandle.Alloc(bytes, GCHandleType.Pinned);
                bitmap.CopyPixels(new PixelRect(size), handle.AddrOfPinnedObject(), bytes.Length, size.Width * BytesPerPixel);
                handle.Free();
            }

            (drawing.AccentBrush, drawing.LineBrush, drawing.LabelBrush) = (accentBrush, lineBrush, labelBrush);

            return Enumerable.Range(0, size.Width * size.Height).Where(index => bytes[index * BytesPerPixel + 3] > 0).Select(index => (index % size.Width, index / size.Width));
        }
    }
}
