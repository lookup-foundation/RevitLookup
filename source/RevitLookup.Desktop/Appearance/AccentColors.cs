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

namespace RevitLookup.Desktop.Appearance;

/// <summary>
///     Contains the shades of the accent color, which the styles of the library read from the resources of the application.
/// </summary>
internal static class AccentColors
{
    /// <summary>
    ///     Gets the resource keys and the shades of the accent color of RevitLookup, from the darkest shade to the lightest one.
    /// </summary>
    public static IReadOnlyList<(string Key, Color Color)> Default { get; } =
    [
        ("SystemAccentColorDark3", Color.FromRgb(0x00, 0x26, 0x42)),
        ("SystemAccentColorDark2", Color.FromRgb(0x00, 0x42, 0x75)),
        ("SystemAccentColorDark1", Color.FromRgb(0x00, 0x5A, 0x9E)),
        ("SystemAccentColor", Color.FromRgb(0x00, 0x78, 0xD7)),
        ("SystemAccentColorLight1", Color.FromRgb(0x42, 0x9C, 0xE3)),
        ("SystemAccentColorLight2", Color.FromRgb(0x76, 0xB9, 0xED)),
        ("SystemAccentColorLight3", Color.FromRgb(0xA6, 0xD8, 0xFF))
    ];

    /// <summary>
    ///     Creates the shades of a color with the lightness of the default shades.
    /// </summary>
    /// <param name="accent">The accent color of Windows.</param>
    /// <returns>The resource keys and the shades in the order of <see cref="Default" />.</returns>
    /// <remarks>The equal lightness preserves the contrast of the buttons, the links, and the selection.</remarks>
    public static IReadOnlyList<(string Key, Color Color)> CreateShades(Color accent)
    {
        var color = accent.ToHsl();

        return Default
            .Select(shade => (shade.Key, new HslColor(alpha: 1, color.H, color.S, shade.Color.ToHsl().L).ToRgb()))
            .ToArray();
    }
}
