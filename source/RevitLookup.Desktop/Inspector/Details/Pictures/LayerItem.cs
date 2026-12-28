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
using Avalonia.Media;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents a layer below the picture of a compound structure.
/// </summary>
internal sealed record LayerItem
{
    private LayerItem()
    {
    }

    /// <summary>
    ///     Gets the name of the material.
    /// </summary>
    public required string Material { get; init; }

    /// <summary>
    ///     Gets the document and the ID of the material, or <see langword="null" /> if the layer has no material.
    /// </summary>
    public required ElementReference? MaterialElement { get; init; }

    /// <summary>
    ///     Gets the function of the layer in the Revit API.
    /// </summary>
    public required string Function { get; init; }

    /// <summary>
    ///     Gets the color of the material, or <see langword="null" /> if the layer has no material.
    /// </summary>
    public required Color? Color { get; init; }

    /// <summary>
    ///     Gets the thickness in millimeters.
    /// </summary>
    public required double Width { get; init; }

    /// <summary>
    ///     Gets the thickness, or the function of a layer without a thickness.
    /// </summary>
    public string Detail => Width > 0 ? string.Create(CultureInfo.InvariantCulture, $"{Width:0.#} mm") : Function;

    /// <summary>
    ///     Creates a <see cref="LayerItem" /> from a layer of the contract.
    /// </summary>
    /// <param name="layer">The layer.</param>
    /// <returns>The <see cref="LayerItem" />.</returns>
    public static LayerItem Create(CompoundStructureLayer layer)
    {
        return new LayerItem
        {
            Material = layer.Material ?? "By category",
            MaterialElement = layer.MaterialElement,
            Function = layer.Function,
            Color = Avalonia.Media.Color.TryParse(layer.Color, out var color) ? color : null,
            Width = layer.WidthMillimeters
        };
    }
}
