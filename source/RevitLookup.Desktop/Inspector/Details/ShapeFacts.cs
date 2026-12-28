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
using RevitLookup.Desktop.Inspector.Details.Pictures;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Creates the facts about the geometry of an element.
/// </summary>
internal static class ShapeFacts
{
    /// <summary>
    ///     Creates the sizes of an element, a room, or a sheet.
    /// </summary>
    /// <param name="inspectedObject">The object.</param>
    /// <param name="supplement">The data that the list doesn't contain, or <see langword="null" /> if Revit hasn't returned it.</param>
    /// <param name="decimalDigitCount">The number of digits after the point in the area, or <see langword="null" /> for all digits.</param>
    /// <returns>The sizes, or an empty list for an object without them.</returns>
    /// <remarks>While Revit reads the geometry, the facts have no text.</remarks>
    public static IEnumerable<Fact> Create(InspectedObject inspectedObject, DetailsSupplement? supplement, int? decimalDigitCount)
    {
        return (inspectedObject.PreviewKind, supplement) switch
        {
            (PreviewKind.Shape, _) when inspectedObject.Element is null => [],
            (PreviewKind.Shape, null) => CreatePending("Bounding box"),
            (PreviewKind.RoomBoundary, null) => CreatePending("Area", "Segments"),
            (PreviewKind.Sheet, null) => CreatePending("Size", "Views"),
            (_, { Preview: ShapePreview { ShapeKind: ShapeKind.BoundingBox, Points: [var min, var max] } }) => [new Fact { Name = "Bounding box", Text = FormatSize(min, max) }],
            (_, { Preview: RoomBoundaryPreview preview }) when BoundaryPicture.Create(preview) is { } boundary => [MemberFacts.CreateConversion("Area", boundary.SquareMeters, " m²", decimalDigitCount), CreateCount("Segments", boundary.Segments.Count)],
            (_, { Preview: SheetPreview sheet }) => [new Fact { Name = "Size", Text = string.Create(CultureInfo.InvariantCulture, $"{sheet.WidthMillimeters:0.#} × {sheet.HeightMillimeters:0.#} mm") }, CreateCount("Views", sheet.Viewports.Count)],
            _ => []
        };
    }

    private static IEnumerable<Fact> CreatePending(params string[] names)
    {
        return names.Select(static name => new Fact { Name = name, Text = null });
    }

    private static Fact CreateCount(string name, int count)
    {
        return new Fact { Name = name, Text = count.ToString("N0", CultureInfo.InvariantCulture) };
    }

    private static string FormatSize(ShapePoint min, ShapePoint max)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{max.XMillimeters - min.XMillimeters:0.#} × {max.YMillimeters - min.YMillimeters:0.#} × {max.ZMillimeters - min.ZMillimeters:0.#} mm");
    }
}
