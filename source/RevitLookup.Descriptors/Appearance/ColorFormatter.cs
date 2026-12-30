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
using Color = System.Drawing.Color;

namespace RevitLookup.Descriptors.Appearance;

/// <summary>
///     Formats a color in the notations of design and web applications.
/// </summary>
/// <remarks>The formats match <see href="https://github.com/microsoft/PowerToys/blob/main/src/modules/colorPicker/ColorPickerUI/Helpers/ColorRepresentationHelper.cs">the color picker of PowerToys</see>.</remarks>
internal static class ColorFormatter
{
    /// <summary>
    ///     Formats a color as a hexadecimal code, for example <c>#0A141E</c>.
    /// </summary>
    /// <remarks>The code of a translucent color starts with its alpha channel, for example <c>#800A141E</c>.</remarks>
    public static string ToHexCode(Color color)
    {
        return color.A is byte.MaxValue ? $"#{color.R:X2}{color.G:X2}{color.B:X2}" : $"#{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}";
    }

    /// <summary>
    ///     Formats a color as a hexadecimal number, for example <c>0a141e</c>.
    /// </summary>
    /// <remarks>The number of a translucent color starts with its alpha channel, for example <c>800a141e</c>.</remarks>
    public static string ToHex(Color color)
    {
        return ToHexCode(color).Substring(1).ToLowerInvariant();
    }

    /// <summary>
    ///     Formats a color as a hexadecimal integer with its alpha channel, for example <c>0xFF0A141E</c>.
    /// </summary>
    public static string ToHexInteger(Color color)
    {
        return FormattableString.Invariant($"0x{color.A:X2}{color.R:X2}{color.G:X2}{color.B:X2}");
    }

    /// <summary>
    ///     Formats a color as a decimal integer, for example <c>660510</c>.
    /// </summary>
    public static string ToDecimal(Color color)
    {
        var value = color.R << 16 | color.G << 8 | color.B;
        return value.ToString(CultureInfo.InvariantCulture);
    }

    /// <summary>
    ///     Formats a color in the RGB space, for example <c>10, 20, 30</c>.
    /// </summary>
    public static string ToRgb(Color color)
    {
        return FormattableString.Invariant($"{color.R}, {color.G}, {color.B}");
    }

    /// <summary>
    ///     Formats a color as a vector of four numbers, the last of which is the alpha channel, for example <c>0.5f, 0.5f, 0.5f, 1f</c>.
    /// </summary>
    public static string ToVector(Color color)
    {
        return FormattableString.Invariant($"{color.R / 255d:0.##}f, {color.G / 255d:0.##}f, {color.B / 255d:0.##}f, {color.A / 255d:0.##}f");
    }

    /// <summary>
    ///     Formats a color in the CMYK space.
    /// </summary>
    public static string ToCmyk(Color color)
    {
        var (cyan, magenta, yellow, blackKey) = ColorSpaceConverter.ToCmyk(color);
        return $"{ToPercent(cyan)}, {ToPercent(magenta)}, {ToPercent(yellow)}, {ToPercent(blackKey)}";
    }

    /// <summary>
    ///     Formats a color in the HSB space.
    /// </summary>
    public static string ToHsb(Color color)
    {
        var (hue, saturation, brightness) = ColorSpaceConverter.ToHsb(color);
        return $"{ToDegrees(hue)}, {ToPercent(saturation)}, {ToPercent(brightness)}";
    }

    /// <summary>
    ///     Formats a color in the HSI space.
    /// </summary>
    public static string ToHsi(Color color)
    {
        var (hue, saturation, intensity) = ColorSpaceConverter.ToHsi(color);
        return $"{ToDegrees(hue)}, {ToPercent(saturation)}, {ToPercent(intensity)}";
    }

    /// <summary>
    ///     Formats a color in the HSL space.
    /// </summary>
    public static string ToHsl(Color color)
    {
        var (hue, saturation, lightness) = ColorSpaceConverter.ToHsl(color);
        return $"{ToDegrees(hue)}, {ToPercent(saturation)}, {ToPercent(lightness)}";
    }

    /// <summary>
    ///     Formats a color in the HSV space.
    /// </summary>
    public static string ToHsv(Color color)
    {
        var (hue, saturation, value) = ColorSpaceConverter.ToHsv(color);
        return $"{ToDegrees(hue)}, {ToPercent(saturation)}, {ToPercent(value)}";
    }

    /// <summary>
    ///     Formats a color in the HWB space.
    /// </summary>
    public static string ToHwb(Color color)
    {
        var (hue, whiteness, blackness) = ColorSpaceConverter.ToHwb(color);
        return $"{ToDegrees(hue)}, {ToPercent(whiteness)}, {ToPercent(blackness)}";
    }

    /// <summary>
    ///     Formats a color in the notation of natural colors (NCol).
    /// </summary>
    public static string ToNaturalColor(Color color)
    {
        var (hue, whiteness, blackness) = ColorSpaceConverter.ToNaturalColor(color);
        return $"{hue}, {ToPercent(whiteness)}, {ToPercent(blackness)}";
    }

    /// <summary>
    ///     Formats a color in the CIE LAB space.
    /// </summary>
    public static string ToCieLab(Color color)
    {
        var (lightness, chromaticityA, chromaticityB) = ColorSpaceConverter.ToCieLab(color);
        return FormattableString.Invariant($"{Math.Round(lightness, 2)}, {Math.Round(chromaticityA, 2)}, {Math.Round(chromaticityB, 2)}");
    }

    /// <summary>
    ///     Formats a color in the CIE XYZ space.
    /// </summary>
    public static string ToCieXyz(Color color)
    {
        var (x, y, z) = ColorSpaceConverter.ToCieXyz(color);
        return FormattableString.Invariant($"{Math.Round(x * 100, 4)}, {Math.Round(y * 100, 4)}, {Math.Round(z * 100, 4)}");
    }

    private static string ToDegrees(double hue)
    {
        return Math.Round(hue).ToString(CultureInfo.InvariantCulture);
    }

    private static string ToPercent(double share)
    {
        return Math.Round(share * 100).ToString(CultureInfo.InvariantCulture) + "%";
    }
}
