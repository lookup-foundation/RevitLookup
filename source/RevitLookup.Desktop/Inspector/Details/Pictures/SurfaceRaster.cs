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

using System.Buffers;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents the triangles of a drawing with the depth of the nearest one at each place.
/// </summary>
/// <remarks>The order of the triangles has no effect on the drawing.</remarks>
internal sealed class SurfaceRaster : IDisposable
{
    private const double DefaultDpi = 96;

    /// <summary>
    ///     The number of samples along a side of a pixel on a screen without scaling.
    /// </summary>
    /// <remarks>The average of the samples makes the borders of the triangles smooth.</remarks>
    private const int SamplesPerPixel = 4;

    private readonly double _renderScaling;
    private readonly int _pixelSamples;
    private readonly double _scale;
    private readonly int _width;
    private readonly int _height;
    private readonly float[] _depths;
    private readonly uint[] _colors;

    /// <summary>
    ///     Creates a <see cref="SurfaceRaster" /> without triangles.
    /// </summary>
    /// <param name="size">The size of the drawing.</param>
    /// <param name="renderScaling">The number of pixels of the screen in a unit of the drawing.</param>
    public SurfaceRaster(Size size, double renderScaling)
    {
        _renderScaling = renderScaling;
        _pixelSamples = (int)Math.Ceiling(SamplesPerPixel / renderScaling);
        _scale = renderScaling * _pixelSamples;
        _width = (int)Math.Ceiling(size.Width * renderScaling) * _pixelSamples;
        _height = (int)Math.Ceiling(size.Height * renderScaling) * _pixelSamples;
        _depths = ArrayPool<float>.Shared.Rent(_width * _height);
        _colors = ArrayPool<uint>.Shared.Rent(_width * _height);

        _depths.AsSpan(0, _width * _height).Fill(float.NegativeInfinity);
        _colors.AsSpan(0, _width * _height).Clear();
    }

    /// <summary>
    ///     Adds a triangle.
    /// </summary>
    /// <param name="first">The first corner in the units of the drawing. A nearer corner has a greater third coordinate.</param>
    /// <param name="second">The second corner.</param>
    /// <param name="third">The third corner.</param>
    /// <param name="color">The opaque color, or <see langword="null" /> for a triangle that only covers the lines behind it.</param>
    public void Add(Vector3D first, Vector3D second, Vector3D third, Color? color)
    {
        first *= _scale;
        second *= _scale;
        third *= _scale;

        var area = GetArea(first, second, third);
        if (area < 0)
        {
            (second, third) = (third, second);
            area = -area;
        }

        // A triangle that the viewer sees from its side has no area
        if (area == 0)
        {
            return;
        }

        var value = color?.ToUInt32() ?? 0;
        var depthStepX = ((second.Z - first.Z) * (third.Y - first.Y) - (third.Z - first.Z) * (second.Y - first.Y)) / area;
        var depthStepY = ((third.Z - first.Z) * (second.X - first.X) - (second.Z - first.Z) * (third.X - first.X)) / area;
        var top = Math.Max((int)Math.Floor(Math.Min(first.Y, Math.Min(second.Y, third.Y))), 0);
        var bottom = Math.Min((int)Math.Ceiling(Math.Max(first.Y, Math.Max(second.Y, third.Y))), _height);

        for (var row = top; row < bottom; row++)
        {
            var y = row + 0.5;
            var (left, right) = (0d, (double)_width);
            Narrow(first, second, y, ref left, ref right);
            Narrow(second, third, y, ref left, ref right);
            Narrow(third, first, y, ref left, ref right);

            var start = (int)Math.Ceiling(left - 0.5);
            var end = Math.Min((int)Math.Floor(right - 0.5), _width - 1);

            // The start of a row without samples can be the greatest integer
            if (start > end)
            {
                continue;
            }

            var depth = first.Z + (start + 0.5 - first.X) * depthStepX + (y - first.Y) * depthStepY;

            for (var index = row * _width + start; index <= row * _width + end; index++, depth += depthStepX)
            {
                if (depth > _depths[index])
                {
                    _depths[index] = (float)depth;
                    _colors[index] = value;
                }
            }
        }
    }

    /// <summary>
    ///     Gets the depth of the nearest triangle at a place.
    /// </summary>
    /// <param name="x">The horizontal coordinate in the units of the drawing.</param>
    /// <param name="y">The vertical coordinate in the units of the drawing.</param>
    /// <returns>The depth, or <see cref="double.NegativeInfinity" /> at a place without triangles.</returns>
    public double GetDepth(double x, double y)
    {
        var column = (int)Math.Floor(x * _scale);
        var row = (int)Math.Floor(y * _scale);

        return column >= 0 && row >= 0 && column < _width && row < _height ? _depths[row * _width + column] / _scale : double.NegativeInfinity;
    }

    /// <summary>
    ///     Draws the triangles.
    /// </summary>
    /// <param name="context">The context of the drawing.</param>
    public void Draw(DrawingContext context)
    {
        using var bitmap = CreateBitmap();
        context.DrawImage(bitmap, new Rect(bitmap.Size / _renderScaling));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        ArrayPool<float>.Shared.Return(_depths);
        ArrayPool<uint>.Shared.Return(_colors);
    }

    private WriteableBitmap CreateBitmap()
    {
        var size = new PixelSize(_width / _pixelSamples, _height / _pixelSamples);
        var bitmap = new WriteableBitmap(size, new Vector(DefaultDpi, DefaultDpi), PixelFormats.Bgra8888, AlphaFormat.Premul);
        using var buffer = bitmap.Lock();
        var pixels = new int[size.Width];

        for (var row = 0; row < size.Height; row++)
        {
            for (var column = 0; column < size.Width; column++)
            {
                pixels[column] = GetAverage(column * _pixelSamples, row * _pixelSamples);
            }

            Marshal.Copy(pixels, 0, buffer.Address + row * buffer.RowBytes, pixels.Length);
        }

        return bitmap;
    }

    private static double GetArea(Vector3D first, Vector3D second, Vector3D third)
    {
        return (second.X - first.X) * (third.Y - first.Y) - (second.Y - first.Y) * (third.X - first.X);
    }

    // The inner side of each edge is to the right of its direction, because the vertical axis points down
    private static void Narrow(Vector3D start, Vector3D end, double y, ref double left, ref double right)
    {
        var height = end.Y - start.Y;
        var distance = (end.X - start.X) * (y - start.Y);

        if (height == 0)
        {
            if (distance < 0)
            {
                right = double.NegativeInfinity;
            }

            return;
        }

        var x = start.X + distance / height;
        if (height > 0)
        {
            right = Math.Min(right, x);
        }
        else
        {
            left = Math.Max(left, x);
        }
    }

    private int GetAverage(int left, int top)
    {
        uint alpha = 0, red = 0, green = 0, blue = 0;

        for (var row = top; row < top + _pixelSamples; row++)
        {
            foreach (var color in _colors.AsSpan(row * _width + left, _pixelSamples))
            {
                alpha += color >> 24;
                red += color >> 16 & 0xFF;
                green += color >> 8 & 0xFF;
                blue += color & 0xFF;
            }
        }

        var count = (uint)(_pixelSamples * _pixelSamples);

        return (int)(alpha / count << 24 | red / count << 16 | green / count << 8 | blue / count);
    }
}
