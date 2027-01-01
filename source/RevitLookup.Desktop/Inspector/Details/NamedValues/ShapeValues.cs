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
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Details.Pictures;
using RevitLookup.Desktop.Inspector.Values;

namespace RevitLookup.Desktop.Inspector.Details.NamedValues;

/// <summary>
///     Creates the named values that describe the geometry of an element.
/// </summary>
internal static class ShapeValues
{
    private const string Separator = " × ";

    /// <summary>
    ///     Creates the sizes of an element, a room, or a sheet.
    /// </summary>
    /// <param name="inspectedObject">The object.</param>
    /// <param name="additionalDetails">The data that the list doesn't contain, or <see langword="null" /> if Revit hasn't returned it.</param>
    /// <param name="numberFormat">The format of the numbers.</param>
    /// <returns>The sizes, or an empty list for an object without them.</returns>
    /// <remarks>While Revit reads the geometry, the named values have no text.</remarks>
    public static IEnumerable<NamedValue> Create(InspectedObject inspectedObject, AdditionalDetails? additionalDetails, NumberFormat numberFormat)
    {
        return (inspectedObject.PreviewKind, additionalDetails) switch
        {
            (PreviewKind.Shape, _) when inspectedObject.Element is null => [],
            (PreviewKind.Shape, null) => CreatePending("Bounding box"),
            (PreviewKind.RoomBoundary, null) => CreatePending("Area", "Segments"),
            (PreviewKind.Sheet, null) => CreatePending("Size", "Views"),
            (_, { Preview: ShapePreview { Size: { Count: > 0 } size } }) => [CreateSize("Bounding box", size, numberFormat)],
            (_, { Preview: RoomBoundaryPreview preview }) when BoundaryPicture.Create(preview) is { } boundary => [NamedValue.CreateQuantity("Area", preview.Area, numberFormat), CreateCount("Segments", boundary.Loops.Sum(static loop => loop.Segments.Count))],
            (_, { Preview: SheetPreview sheet }) => [CreateSize("Size", [sheet.Width, sheet.Height], numberFormat), CreateCount("Views", sheet.Viewports.Count)],
            _ => []
        };
    }

    private static IEnumerable<NamedValue> CreatePending(params string[] names)
    {
        return names.Select(static name => new NamedValue { Name = name, Text = null });
    }

    private static NamedValue CreateCount(string name, int count)
    {
        return new NamedValue { Name = name, Text = count.ToString("N0", CultureInfo.InvariantCulture) };
    }

    private static NamedValue CreateSize(string name, IReadOnlyList<QuantityValue> sizes, NumberFormat numberFormat)
    {
        return NamedValue.CreateQuantities(name, sizes, Separator, numberFormat);
    }
}
