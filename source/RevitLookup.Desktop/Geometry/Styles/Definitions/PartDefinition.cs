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
using LookupFoundation.UI.Avalonia.Icons;
using RevitLookup.Contracts.Geometry;

namespace RevitLookup.Desktop.Geometry.Styles.Definitions;

/// <summary>
///     Represents a part of a shape that a person can hide.
/// </summary>
/// <param name="Part">The part.</param>
/// <param name="Name">The name for a person, in the plural if a shape has several parts of this kind.</param>
/// <param name="ReadDefaultColor">The function that reads the color before a change, or <see langword="null" /> if other parts determine the color.</param>
internal sealed record PartDefinition(ShapePart Part, string Name, Func<ColorSet, Color>? ReadDefaultColor)
{
    /// <summary>
    ///     Gets the explanation of the name, or <see langword="null" /> if the name is enough.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    ///     Gets the icon.
    /// </summary>
    public Symbol Icon => Part switch
    {
        ShapePart.Surface => Symbol.Rhombus,
        ShapePart.Mesh => Symbol.Triangle,
        ShapePart.Normals => Symbol.ArrowExport,
        ShapePart.Edges => Symbol.BorderOutsideThick,
        ShapePart.Axes => Symbol.ArrowMove,
        ShapePart.Curve => Symbol.Line,
        ShapePart.Direction => Symbol.ArrowRouting,
        ShapePart.Planes => Symbol.SquaresNested,
        ShapePart.XAxis => Symbol.ArrowRight,
        ShapePart.YAxis => Symbol.ArrowUpRight,
        _ => Symbol.ArrowUp
    };

    /// <summary>
    ///     Gets a value indicating whether a person can select the color of the part.
    /// </summary>
    public bool HasColor => ReadDefaultColor is not null;

    /// <summary>
    ///     Reads the color of the part.
    /// </summary>
    /// <param name="settings">The settings of the shape.</param>
    /// <param name="colorSet">The set with the color.</param>
    /// <returns>The color.</returns>
    /// <remarks>The default replaces a damaged color of the file.</remarks>
    public Color GetColor(ShapeSettings settings, ColorSet colorSet)
    {
        return Color.TryParse(settings.GetPart(Part).GetColor(colorSet), out var color) ? Color.FromRgb(color.R, color.G, color.B) : ReadDefaultColor?.Invoke(colorSet) ?? default;
    }

    /// <summary>
    ///     Determines whether a person has changed the visibility or the color of the part.
    /// </summary>
    /// <param name="settings">The settings of the shape.</param>
    /// <param name="colorSet">The set with the color.</param>
    /// <returns><see langword="true" /> if a value differs from its default; otherwise, <see langword="false" />.</returns>
    public bool HasChanges(ShapeSettings settings, ColorSet colorSet)
    {
        return !settings.GetPart(Part).IsVisible || ReadDefaultColor is not null && GetColor(settings, colorSet) != ReadDefaultColor(colorSet);
    }

    /// <summary>
    ///     Creates the style of the part for Revit.
    /// </summary>
    /// <param name="settings">The settings of the shape.</param>
    /// <param name="colorSet">The set with the color.</param>
    /// <returns>The style.</returns>
    public ShapePartStyle CreateStyle(ShapeSettings settings, ColorSet colorSet)
    {
        return new ShapePartStyle
        {
            Part = Part,
            Color = HasColor ? Format(GetColor(settings, colorSet)) : null,
            IsVisible = settings.GetPart(Part).IsVisible
        };
    }

    /// <summary>
    ///     Converts a color to its code.
    /// </summary>
    /// <param name="color">The color.</param>
    /// <returns>The code in the form <c>#RRGGBB</c>.</returns>
    public static string Format(Color color)
    {
        return $"#{color.R:X2}{color.G:X2}{color.B:X2}";
    }
}
