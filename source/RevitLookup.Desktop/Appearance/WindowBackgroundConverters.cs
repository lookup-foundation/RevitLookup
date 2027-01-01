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

using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace RevitLookup.Desktop.Appearance;

/// <summary>
///     Contains the converters of the background of a window.
/// </summary>
internal static class WindowBackgroundConverters
{
    /// <summary>
    ///     Gets the converter from a <see cref="WindowBackground" /> to the effect that the window requests from the system.
    /// </summary>
    public static IValueConverter ToTransparencyLevelHint { get; } = new FuncValueConverter<WindowBackground, IReadOnlyList<WindowTransparencyLevel>>(static background => background switch
    {
        WindowBackground.Blur => [WindowTransparencyLevel.Blur],
        WindowBackground.Acrylic => [WindowTransparencyLevel.AcrylicBlur],
        WindowBackground.Mica => [WindowTransparencyLevel.Mica],
        _ => [WindowTransparencyLevel.None]
    });

    /// <summary>
    ///     Gets the converter from a <see cref="WindowBackground" /> and the effect that the system draws to the text under the setting.
    /// </summary>
    public static IMultiValueConverter ToDescription { get; } = new FuncMultiValueConverter<object?, string>(static values => values.ToArray() switch
    {
        [WindowBackground.Blur, WindowTransparencyLevel level] when level == WindowTransparencyLevel.Blur => "Blurred desktop behind the window",
        [WindowBackground.Acrylic, WindowTransparencyLevel level] when level == WindowTransparencyLevel.AcrylicBlur => "Translucent, like frosted glass",
        [WindowBackground.Mica, WindowTransparencyLevel level] when level == WindowTransparencyLevel.Mica => "Light tint of the desktop wallpaper",
        [(WindowBackground.Blur or WindowBackground.Acrylic or WindowBackground.Mica) and var background, _] => $"{background} isn't available on this computer",
        _ => "Plain color"
    });
}
