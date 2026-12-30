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

using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;

namespace RevitLookup.Desktop.Appearance;

/// <summary>
///     Contains the attached properties that draw the background of a window.
/// </summary>
/// <remarks>A window with a drawn effect has the class <c>translucent</c>.</remarks>
internal static partial class WindowBackdrop
{
    private const string TranslucentClass = "translucent";

    static WindowBackdrop()
    {
        BackgroundProperty.Changed.AddClassHandler<Window, WindowBackground>(OnBackgroundChanged);
        TopLevel.ActualTransparencyLevelProperty.Changed.AddClassHandler<Window, WindowTransparencyLevel>((window, _) => Update(window));
    }

    /// <summary>
    ///     Gets the converter from <see cref="GetBackgroundProperty" /> and <see cref="GetIsReplacedProperty" /> to the text under the setting.
    /// </summary>
    public static IMultiValueConverter ToDescription { get; } = new FuncMultiValueConverter<object?, string>(static values => values.ToArray() switch
    {
        [WindowBackground background, true] => $"{background} isn't available on this computer",
        [WindowBackground.Blur, _] => "Blurred desktop behind the window",
        [WindowBackground.Acrylic, _] => "Translucent, like frosted glass",
        [WindowBackground.Mica, _] => "Light tint of the desktop wallpaper",
        _ => "Plain color"
    });

    /// <summary>
    ///     Gets the background that the window requests from the system.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns>The background of the settings.</returns>
    [GeneratedAttachedProperty]
    public static partial WindowBackground GetBackground(Window window);

    /// <summary>
    ///     Gets a value indicating whether the window shows a solid background in place of the requested effect.
    /// </summary>
    /// <param name="window">The window.</param>
    /// <returns><see langword="true" /> if the system doesn't draw the effect; otherwise, <see langword="false" />.</returns>
    [GeneratedAttachedProperty]
    public static partial bool GetIsReplaced(Window window);

    private static void OnBackgroundChanged(Window window, AvaloniaPropertyChangedEventArgs<WindowBackground> eventArgs)
    {
        window.TransparencyLevelHint = eventArgs.NewValue.Value switch
        {
            WindowBackground.Blur => [WindowTransparencyLevel.Blur],
            WindowBackground.Acrylic => [WindowTransparencyLevel.AcrylicBlur],
            WindowBackground.Mica => [WindowTransparencyLevel.Mica],
            _ => [WindowTransparencyLevel.None]
        };

        Update(window);
    }

    // The system applies the effect after the request and can apply another one, for example a plain transparency
    private static void Update(Window window)
    {
        var level = window.ActualTransparencyLevel;
        var isRequested = GetBackground(window) is WindowBackground.Blur or WindowBackground.Acrylic or WindowBackground.Mica;
        var isDrawn = level == WindowTransparencyLevel.Blur || level == WindowTransparencyLevel.AcrylicBlur || level == WindowTransparencyLevel.Mica;

        window.Classes.Set(TranslucentClass, isRequested && isDrawn);
        SetIsReplaced(window, isRequested && !isDrawn);
    }
}
