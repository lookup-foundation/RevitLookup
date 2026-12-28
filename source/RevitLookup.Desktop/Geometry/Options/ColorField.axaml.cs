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

using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using Avalonia.VisualTree;

namespace RevitLookup.Desktop.Geometry.Options;

/// <summary>
///     Represents a color with its lighter and darker shades.
/// </summary>
/// <remarks>A click on a shade selects it. A click on the color opens the palette, and Esc in the palette restores the previous color.</remarks>
internal sealed partial class ColorField : UserControl
{
    private const double ShadeStep = 0.15;

    private Color _previousColor;

    /// <summary>
    ///     Initializes a new instance of the <see cref="ColorField" /> class.
    /// </summary>
    public ColorField()
    {
        InitializeComponent();
        Picker.TemplateApplied += OnPickerTemplateApplied;
    }

    /// <summary>
    ///     Gets the converter from a color and a number of steps to the brush of a shade.
    /// </summary>
    public static IValueConverter ToShadeBrush { get; } = new FuncValueConverter<Color, string, IBrush>(static (color, steps) => new ImmutableSolidColorBrush(GetShade(color, steps)));

    /// <summary>
    ///     Gets the converter from a color and a number of steps to the code of a shade.
    /// </summary>
    public static IValueConverter ToShadeCode { get; } = new FuncValueConverter<Color, string, string>(static (color, steps) => PartDefinition.Format(GetShade(color, steps)));

    /// <summary>
    ///     Gets the converter from a color to the brush of the field.
    /// </summary>
    public static IValueConverter ToBrush { get; } = new FuncValueConverter<Color, IBrush>(static color => new ImmutableSolidColorBrush(color));

    /// <summary>
    ///     Gets the converter from a color to the brush of its code.
    /// </summary>
    public static IValueConverter ToTextBrush { get; } = new FuncValueConverter<Color, IBrush>(static color => HasDarkText(color) ? Brushes.Black : Brushes.White);

    /// <summary>
    ///     Gets the converter from a color to its code.
    /// </summary>
    public static IValueConverter ToCode { get; } = new FuncValueConverter<Color, string>(PartDefinition.Format);

    /// <summary>
    ///     Gets or sets the color.
    /// </summary>
    [GeneratedStyledProperty(DefaultBindingMode = BindingMode.TwoWay)]
    public partial Color Color { get; set; }

    /// <summary>
    ///     Calculates a lighter or a darker shade of a color.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <param name="steps">The number of steps. A positive number returns a lighter shade.</param>
    /// <returns>The shade.</returns>
    /// <remarks>If the color has the full brightness, a lighter shade has a lower saturation.</remarks>
    public static Color GetShade(Color color, int steps)
    {
        var components = color.ToHsv();
        var value = components.V + steps * ShadeStep;
        var saturation = value > 1 ? components.S * (2 - value) : components.S;

        return HsvColor.ToRgb(components.H, saturation, Math.Clamp(value, 0, 1));
    }

    private static Color GetShade(Color color, string? steps)
    {
        return GetShade(color, int.Parse(steps!, CultureInfo.InvariantCulture));
    }

    // The contrast of black is higher than the contrast of white above this luminance: https://www.w3.org/TR/WCAG22/#dfn-contrast-ratio
    private static bool HasDarkText(Color color)
    {
        return 0.2126 * GetLinear(color.R) + 0.7152 * GetLinear(color.G) + 0.0722 * GetLinear(color.B) > Math.Sqrt(1.05 * 0.05) - 0.05;

        static double GetLinear(byte value)
        {
            var channel = value / 255.0;

            return channel <= 0.04045 ? channel / 12.92 : Math.Pow((channel + 0.055) / 1.055, 2.4);
        }
    }

    private void OnPickerTemplateApplied(object? sender, TemplateAppliedEventArgs eventArgs)
    {
        if (Picker.GetVisualDescendants().OfType<DropDownButton>().FirstOrDefault()?.Flyout is Flyout { Content: Control content } palette)
        {
            palette.Opened += OnPaletteOpened;
            content.AddHandler(KeyDownEvent, OnPaletteKeyDown, RoutingStrategies.Tunnel);
        }
    }

    private void OnShadeButtonClick(object? sender, RoutedEventArgs eventArgs)
    {
        Color = GetShade(Color, (string?)((Button)sender!).Tag);
    }

    private void OnPaletteOpened(object? sender, EventArgs eventArgs)
    {
        _previousColor = Color;
    }

    private void OnPaletteKeyDown(object? sender, KeyEventArgs eventArgs)
    {
        if (eventArgs.Key is Key.Escape)
        {
            Color = _previousColor;
        }
    }
}
