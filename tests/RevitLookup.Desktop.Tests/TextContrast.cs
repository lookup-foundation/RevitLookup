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
using Avalonia.Controls.Documents;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.VisualTree;
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Desktop.Windows;

namespace RevitLookup.Desktop.Tests;

/// <summary>
///     Represents the contrast of a visible text with the pixels around it.
/// </summary>
/// <param name="Text">The text.</param>
/// <param name="IsIcon">A value indicating whether the text is the glyph of an icon.</param>
/// <param name="Ratio">The ratio by the formula of WCAG 2.2, from 1 to 21.</param>
/// <param name="Color">The color of the text.</param>
/// <param name="Background">The color behind the text.</param>
internal sealed record TextContrast(string Text, bool IsIcon, double Ratio, Color Color, Color Background)
{
    /// <summary>
    ///     Measures each enabled text and icon of a window.
    /// </summary>
    /// <param name="window">The visible window.</param>
    /// <returns>The contrast of each text and icon.</returns>
    public static IReadOnlyList<TextContrast> Measure(MainWindow window)
    {
        using var frame = window.CaptureRenderedFrame()!;

        return window.FindVisible<TextBlock>()
            .Where(text => text.IsEffectivelyEnabled && !string.IsNullOrEmpty(text.VisibleText) && !IsBelowWindow(text) && !IsScrolledOut(text))
            .SelectMany(text => FindParts(text).Select(part => Measure(text, part.Text, part.Foreground, GetColor(frame, window.GetPlace(text).TopLeft))))
            .ToArray();

        // A table and a tree create the row after the last visible one
        bool IsBelowWindow(TextBlock text)
        {
            return text.GetVisualAncestors().Any(static visual => visual is DataGridRow or TreeDataGridRow) && window.GetPlace(text).Top >= window.ClientSize.Height;
        }

        bool IsScrolledOut(TextBlock text)
        {
            return text.GetVisualAncestors().OfType<ScrollContentPresenter>().Any(viewport => window.GetPlace(text).Top >= window.GetPlace(viewport).Bottom || window.GetPlace(text).Left >= window.GetPlace(viewport).Right);
        }
    }

    private static IEnumerable<(string Text, IBrush Foreground)> FindParts(TextBlock text)
    {
        return text.Inlines is { Count: > 0 } parts
            ? parts.OfType<Run>().Where(static run => !string.IsNullOrEmpty(run.Text)).Select(static run => (run.Text!, run.Foreground!))
            : [(text.Text!, text.Foreground!)];
    }

    private static TextContrast Measure(TextBlock text, string content, IBrush foreground, Color background)
    {
        var color = ((ISolidColorBrush)foreground).Color;
        var opacity = text.GetSelfAndVisualAncestors().Aggregate(color.A / 255.0 * foreground.Opacity, (value, visual) => value * visual.Opacity);
        var visibleColor = Color.FromRgb(Blend(color.R, background.R), Blend(color.G, background.G), Blend(color.B, background.B));
        var (first, second) = (GetLuminance(visibleColor), GetLuminance(background));

        return new TextContrast(content, text.TemplatedParent is IconElement, (Math.Max(first, second) + 0.05) / (Math.Min(first, second) + 0.05), visibleColor, background);

        byte Blend(byte above, byte below)
        {
            return (byte)Math.Round(above * opacity + below * (1 - opacity));
        }
    }

    private static Color GetColor(WriteableBitmap frame, Point point)
    {
        using var pixels = frame.Lock();
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(point.Y, pixels.Size.Height);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(point.X, pixels.Size.Width);

        var value = Marshal.ReadInt32(pixels.Address, (int)point.Y * pixels.RowBytes + (int)point.X * sizeof(int));

        return pixels.Format == Avalonia.Platform.PixelFormats.Rgba8888
            ? Color.FromRgb((byte)value, (byte)(value >> 8), (byte)(value >> 16))
            : Color.FromUInt32((uint)value);
    }

    private static double GetLuminance(Color color)
    {
        return 0.2126 * GetLinear(color.R) + 0.7152 * GetLinear(color.G) + 0.0722 * GetLinear(color.B);

        static double GetLinear(byte value)
        {
            var channel = value / 255.0;

            return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }
    }
}
