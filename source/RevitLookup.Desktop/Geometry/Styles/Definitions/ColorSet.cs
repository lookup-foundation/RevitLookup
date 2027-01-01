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

using Avalonia.Media;
using Avalonia.Styling;

namespace RevitLookup.Desktop.Geometry.Styles.Definitions;

/// <summary>
///     Represents the colors of the shapes for a light or a dark background.
/// </summary>
/// <remarks>The colors are shades of the default accent color of Windows. The contrast of the lines to the surfaces is at least 4.5:1, on a white view for the light set and on a black view for the dark set.</remarks>
internal sealed record ColorSet
{
    private ColorSet()
    {
    }

    /// <summary>
    ///     Gets the colors for a light background.
    /// </summary>
    public static ColorSet Light { get; } = new()
    {
        Theme = ThemeVariant.Light,
        SurfaceColor = Color.FromRgb(0x00, 0x78, 0xD4),
        LineColor = Color.FromRgb(0x00, 0x26, 0x42)
    };

    /// <summary>
    ///     Gets the colors for a dark background.
    /// </summary>
    public static ColorSet Dark { get; } = new()
    {
        Theme = ThemeVariant.Dark,
        SurfaceColor = Color.FromRgb(0x00, 0x5A, 0x9E),
        LineColor = Color.FromRgb(0xA6, 0xD8, 0xFF)
    };

    /// <summary>
    ///     Gets the sets in the order light, dark.
    /// </summary>
    public static IReadOnlyList<ColorSet> All { get; } = [Light, Dark];

    /// <summary>
    ///     Gets the theme that has the background of the set.
    /// </summary>
    public required ThemeVariant Theme { get; init; }

    /// <summary>
    ///     Gets the default color of the surfaces.
    /// </summary>
    public required Color SurfaceColor { get; init; }

    /// <summary>
    ///     Gets the default color of the edges, the meshes, and the curves.
    /// </summary>
    public required Color LineColor { get; init; }

    /// <summary>
    ///     Selects the set for the background of a view.
    /// </summary>
    /// <param name="background">The color of the background.</param>
    /// <returns>The set whose default lines have the higher contrast to the background.</returns>
    public static ColorSet Select(Color background)
    {
        return GetContrast(Light.LineColor, background) >= GetContrast(Dark.LineColor, background) ? Light : Dark;
    }

    // Contrast ratio of WCAG 2.2: https://www.w3.org/TR/WCAG22/#dfn-contrast-ratio
    private static double GetContrast(Color first, Color second)
    {
        var (firstLuminance, secondLuminance) = (GetLuminance(first), GetLuminance(second));

        return (Math.Max(firstLuminance, secondLuminance) + 0.05) / (Math.Min(firstLuminance, secondLuminance) + 0.05);
    }

    // Relative luminance of WCAG 2.2: https://www.w3.org/TR/WCAG22/#dfn-relative-luminance
    private static double GetLuminance(Color color)
    {
        return 0.2126 * GetLinear(color.R) + 0.7152 * GetLinear(color.G) + 0.0722 * GetLinear(color.B);
    }

    private static double GetLinear(byte channel)
    {
        var value = channel / 255d;

        return value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);
    }
}
