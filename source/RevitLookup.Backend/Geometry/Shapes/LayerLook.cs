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
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Geometry;

namespace RevitLookup.Backend.Geometry.Shapes;

/// <summary>
///     Represents the color of a layer.
/// </summary>
/// <param name="Red">The red channel.</param>
/// <param name="Green">The green channel.</param>
/// <param name="Blue">The blue channel.</param>
/// <param name="Transparency">The transparency from 0 to 1.</param>
/// <param name="IsVisible"><see langword="true" /> if the view contains the layer; otherwise, <see langword="false" />.</param>
internal readonly record struct LayerLook(byte Red, byte Green, byte Blue, double Transparency, bool IsVisible)
{
    /// <summary>
    ///     Reads the color of a layer from the look of its shape.
    /// </summary>
    /// <param name="style">The look of the shape.</param>
    /// <param name="layer">The layer.</param>
    /// <returns>The color. Lines aren't transparent.</returns>
    /// <exception cref="ContractException">The color doesn't have the form <c>#RRGGBB</c>.</exception>
    public static LayerLook FromStyle(ShapeStyle style, ShapeLayer layer)
    {
        var color = FindPart(style, layer.ColorPart)?.Color ?? style.Color;
        if (color.Length != 7 || color[0] != '#' || !int.TryParse(color.Substring(1), NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out var channels))
        {
            throw new ContractException(new InvalidArgumentError { ParameterName = nameof(ShapeStyle.Color), Message = $"The color '{color}' doesn't have the form #RRGGBB." });
        }

        var isVisible = FindPart(style, layer.Part)?.IsVisible != false && FindPart(style, layer.ColorPart)?.IsVisible != false;

        return new LayerLook((byte)(channels >> 16), (byte)(channels >> 8), (byte)channels, layer.IsSurface ? style.TransparencyPercent / 100d : 0, isVisible);
    }

    private static ShapePartStyle? FindPart(ShapeStyle style, ShapePart part)
    {
        return style.Parts?.FirstOrDefault(partStyle => partStyle.Part == part);
    }
}
