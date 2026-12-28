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

namespace RevitLookup.Playground.Model.Elements;

/// <summary>
///     Defines the places of the views on the sheets.
/// </summary>
internal static class SheetLayout
{
    // The size A1 of ISO 216
    private const double WidthMillimeters = 841;
    private const double HeightMillimeters = 594;

    private static readonly SheetViewport[] Viewports =
    [
        new() { Name = "Plan", XMillimeters = 40, YMillimeters = 40, WidthMillimeters = 420, HeightMillimeters = 514 },
        new() { Name = "Plan", XMillimeters = 500, YMillimeters = 320, WidthMillimeters = 200, HeightMillimeters = 234 },
        new() { Name = "Plan", XMillimeters = 500, YMillimeters = 40, WidthMillimeters = 200, HeightMillimeters = 240 }
    ];

    /// <summary>
    ///     Selects the views on a sheet.
    /// </summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>From one to three views, as many as the sheet has places.</returns>
    public static IReadOnlyList<SampleElement> GetViews(SampleElement sheet)
    {
        var views = sheet.Document.GetElements("Views");
        var viewportCount = Viewports.Length - sheet.Index % Viewports.Length;

        return Enumerable.Range(sheet.Index, viewportCount).Select(index => views[index % views.Count]).ToArray();
    }

    /// <summary>
    ///     Creates the drawing of a sheet.
    /// </summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The data of the drawing.</returns>
    public static SheetPreview CreatePreview(SampleElement sheet)
    {
        return new SheetPreview
        {
            WidthMillimeters = WidthMillimeters,
            HeightMillimeters = HeightMillimeters,
            Viewports = Viewports.Zip(GetViews(sheet), static (viewport, view) => viewport with { Name = view.Name }).ToArray()
        };
    }
}
