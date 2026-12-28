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
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Creates the facts about the geometry of an element.
/// </summary>
internal static class ShapeFacts
{
    /// <summary>
    ///     Creates the size of the box around an element.
    /// </summary>
    /// <param name="inspectedObject">The object.</param>
    /// <param name="supplement">The data that the list doesn't contain, or <see langword="null" /> if Revit hasn't returned it.</param>
    /// <returns>The size, or an empty list for an object that isn't an element with a box.</returns>
    /// <remarks>While Revit reads the box, the fact has no text.</remarks>
    public static IEnumerable<Fact> Create(InspectedObject inspectedObject, DetailsSupplement? supplement)
    {
        if (inspectedObject is not { Element: not null, PreviewKind: PreviewKind.Shape })
        {
            return [];
        }

        return supplement switch
        {
            null => [new Fact { Name = "Bounding box", Text = null }],
            { Preview: ShapePreview { ShapeKind: ShapeKind.BoundingBox, Points: [var min, var max] } } => [new Fact { Name = "Bounding box", Text = FormatSize(min, max) }],
            _ => []
        };
    }

    private static string FormatSize(ShapePoint min, ShapePoint max)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{max.XMillimeters - min.XMillimeters:0.#} × {max.YMillimeters - min.YMillimeters:0.#} × {max.ZMillimeters - min.ZMillimeters:0.#} mm");
    }
}
