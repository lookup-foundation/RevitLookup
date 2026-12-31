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

using Bogus;
using RevitLookup.Playground.Revit.Model.Elements.Members;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Defines the formats of the sheets and the places of the views on them.
/// </summary>
internal static class SheetLayout
{
    /// <summary>
    ///     The number of the sheets in the project.
    /// </summary>
    public const int SheetCount = 37;

    private const int MaximumViewCount = 3;

    /// <summary>
    ///     The largest number of the views on the sheets. The other views of the project are working views.
    /// </summary>
    private const int PlacedViewCount = 56;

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
    ///     The first and the last view of each sheet. Revit places a view only on one sheet.
    /// </summary>
    private static readonly Range[] ViewRanges = CreateViewRanges();

    /// <summary>
    ///     Returns the number of a sheet.
    /// </summary>
    /// <param name="index">The index of the sheet.</param>
    /// <returns>The letter of the architects with a number.</returns>
    public static string GetNumber(int index)
    {
        return $"A{100 + index}";
    }

    /// <summary>
    ///     Returns the title of a sheet.
    /// </summary>
    /// <param name="index">The index of the sheet.</param>
    /// <returns>The name of the first view.</returns>
    public static string GetTitle(int index)
    {
        return $"{ViewNames.GetPlanName(ViewRanges[index].Start.Value)} Plan";
    }

    /// <summary>
    ///     Finds the sheet that contains a view.
    /// </summary>
    /// <param name="viewIndex">The index of the view.</param>
    /// <returns>The index of the sheet, or <see langword="null" /> if no sheet contains the view.</returns>
    public static int? FindSheetIndex(int viewIndex)
    {
        return Array.FindIndex(ViewRanges, range => range.Start.Value <= viewIndex && viewIndex < range.End.Value) is var sheetIndex and >= 0 ? sheetIndex : null;
    }

    /// <summary>
    ///     Selects the views on a sheet.
    /// </summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>From one to three views, or fewer if a person deleted some of them.</returns>
    public static IReadOnlyList<SampleElement> GetViews(SampleElement sheet)
    {
        var range = ViewRanges[sheet.Index];

        return [.. sheet.Document.GetElements("Views").Where(view => range.Start.Value <= view.Index && view.Index < range.End.Value)];
    }

    /// <summary>
    ///     Returns the format of a sheet.
    /// </summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The width and the height in millimeters.</returns>
    public static (double Width, double Height) GetFormat(SampleElement sheet)
    {
        return CreateRandom(sheet).ArrayElement(Formats);
    }

    /// <summary>
    ///     Returns the places of the views on a sheet.
    /// </summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The viewports.</returns>
    public static IReadOnlyList<ProjectElement> GetViewports(SampleElement sheet)
    {
        var random = CreateRandom(sheet);
        var (width, height) = random.ArrayElement(Formats);
        var views = GetViews(sheet);

        var areaWidth = width - FilingMargin - Margin - TitleBlockWidth;
        var areaHeight = height - 2 * Margin;
        var firstWidth = views.Count == 1 ? areaWidth : Math.Round(areaWidth * random.Double(0.5, 0.7));
        var secondHeight = views.Count == MaximumViewCount ? Math.Round(areaHeight * random.Double(0.4, 0.6)) : areaHeight;

        (double X, double Y, double Width, double Height)[] places =
        [
            (FilingMargin, Margin, firstWidth, areaHeight),
            (FilingMargin + firstWidth + Margin, Margin, areaWidth - firstWidth - Margin, secondHeight),
            (FilingMargin + firstWidth + Margin, 2 * Margin + secondHeight, areaWidth - firstWidth - Margin, areaHeight - secondHeight - Margin)
        ];

        return [.. views.Zip(places, (view, place) => new SheetPlace(sheet, view, place.X, place.Y, place.Width, place.Height)).Select(ProjectElement.GetViewport)];
    }

    private static Randomizer CreateRandom(SampleElement sheet)
    {
        return sheet.Document.CreateRandom($"{sheet.Category.Name}/{sheet.Index}");
    }

    /// <summary>
    ///     Divides the views among the sheets. Each sheet has one view, and the remaining views follow the generator.
    /// </summary>
    private static Range[] CreateViewRanges()
    {
        var random = SampleRandom.Create("Sheets/Views");
        var remainingCount = PlacedViewCount - SheetCount;
        var ranges = new Range[SheetCount];
        var start = 0;

        foreach (var index in Enumerable.Range(0, SheetCount))
        {
            var additionalCount = Math.Min(remainingCount, random.WeightedRandom([0, 1, 2], [0.6f, 0.28f, 0.12f]));
            var end = start + 1 + additionalCount;

            ranges[index] = start..end;
            remainingCount -= additionalCount;
            start = end;
        }

        return ranges;
    }
}

/// <summary>
///     Represents the place of a view on a sheet.
/// </summary>
/// <param name="Sheet">The sheet.</param>
/// <param name="View">The view.</param>
/// <param name="X">The distance from the left side of the sheet in millimeters.</param>
/// <param name="Y">The distance from the bottom of the sheet in millimeters.</param>
/// <param name="Width">The width in millimeters.</param>
/// <param name="Height">The height in millimeters.</param>
internal sealed record SheetPlace(SampleElement Sheet, SampleElement View, double X, double Y, double Width, double Height)
{
    /// <summary>
    ///     Creates the limits of the place.
    /// </summary>
    /// <returns>The limits in feet.</returns>
    public Outline CreateOutline()
    {
        return new Outline(CreatePoint(X, Y), CreatePoint(X + Width, Y + Height));

        static XYZ CreatePoint(double x, double y) => SampleGeometry.CreatePoint(new SpacePoint(x / 1000, y / 1000, 0));
    }
}
