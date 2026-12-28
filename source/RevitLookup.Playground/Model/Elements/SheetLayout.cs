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

using RevitLookup.Contracts.Inspection.Previews;
using RevitLookup.Playground.Model.Units;

namespace RevitLookup.Playground.Model.Elements;

/// <summary>
///     Defines the formats of the sheets and the places of the views on them.
/// </summary>
internal static class SheetLayout
{
    private const int MaximumViewCount = 3;

    /// <summary>
    ///     The width of the title block in millimeters.
    /// </summary>
    /// <remarks>ISO 7200 defines the width.</remarks>
    private const double TitleBlockWidth = 180;

    /// <summary>
    ///     The margin at the left side in millimeters.
    /// </summary>
    /// <remarks>ISO 5457 defines the margins.</remarks>
    private const double FilingMargin = 20;

    /// <summary>
    ///     The margin at the other sides and the distance between two views in millimeters.
    /// </summary>
    private const double Margin = 10;

    /// <summary>
    ///     The formats from A3 to A0 of ISO 216 in millimeters.
    /// </summary>
    private static readonly (double Width, double Height)[] Formats = [(420, 297), (594, 420), (841, 594), (1189, 841)];

    /// <summary>
    ///     Selects the views on a sheet.
    /// </summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>From one to three views.</returns>
    public static IReadOnlyList<SampleElement> GetViews(SampleElement sheet)
    {
        var views = sheet.Document.GetElements("Views");
        var viewportCount = MaximumViewCount - sheet.Index % MaximumViewCount;

        return Enumerable.Range(sheet.Index, viewportCount).Select(index => views[index % views.Count]).ToArray();
    }

    /// <summary>
    ///     Creates the drawing of a sheet.
    /// </summary>
    /// <param name="sheet">The sheet.</param>
    /// <param name="units">The units of the quantities.</param>
    /// <returns>The data of the drawing.</returns>
    public static SheetPreview CreatePreview(SampleElement sheet, ProjectUnits units)
    {
        var random = SampleRandom.Create($"{sheet.Category.Name}/{sheet.Index}");
        var (width, height) = random.ArrayElement(Formats);
        var views = GetViews(sheet);

        var areaWidth = width - FilingMargin - Margin - TitleBlockWidth;
        var areaHeight = height - 2 * Margin;
        var firstWidth = views.Count == 1 ? areaWidth : Math.Round(areaWidth * random.Double(0.5, 0.7));
        var secondHeight = views.Count == MaximumViewCount ? Math.Round(areaHeight * random.Double(0.4, 0.6)) : areaHeight;

        SheetViewport[] viewports =
        [
            new() { Name = string.Empty, XMillimeters = FilingMargin, YMillimeters = Margin, WidthMillimeters = firstWidth, HeightMillimeters = areaHeight },
            new() { Name = string.Empty, XMillimeters = FilingMargin + firstWidth + Margin, YMillimeters = Margin, WidthMillimeters = areaWidth - firstWidth - Margin, HeightMillimeters = secondHeight },
            new() { Name = string.Empty, XMillimeters = FilingMargin + firstWidth + Margin, YMillimeters = 2 * Margin + secondHeight, WidthMillimeters = areaWidth - firstWidth - Margin, HeightMillimeters = areaHeight - secondHeight - Margin }
        ];

        return new SheetPreview
        {
            WidthMillimeters = width,
            HeightMillimeters = height,
            Width = units.Convert(SampleQuantity.FromMillimeters(width)),
            Height = units.Convert(SampleQuantity.FromMillimeters(height)),
            Viewports = viewports.Zip(views, static (viewport, view) => viewport with { Name = view.Name }).ToArray()
        };
    }
}
