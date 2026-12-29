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
using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the values of a plan, a sheet, and a schedule.
/// </summary>
internal static class ViewValues
{
    /// <summary>
    ///     The scales of the plans.
    /// </summary>
    private static readonly int[] Scales = [50, 100, 200];

    /// <summary>
    ///     Selects the scale of a view.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <returns>The number of the units of the building in one unit of the paper.</returns>
    public static int GetScale(SampleElement view)
    {
        return IsPlan(view) ? view.CreateRandom("Scale").WeightedRandom(Scales, [0.25f, 0.6f, 0.15f]) : 1;
    }

    /// <summary>
    ///     Selects the detail level of a view.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <returns>The level that corresponds to the scale of a plan.</returns>
    public static ViewDetailLevel GetDetailLevel(SampleElement view)
    {
        return !IsPlan(view) ? ViewDetailLevel.Undefined : GetScale(view) switch
        {
            <= 50 => ViewDetailLevel.Fine,
            <= 100 => ViewDetailLevel.Medium,
            _ => ViewDetailLevel.Coarse
        };
    }

    /// <summary>
    ///     Finds the level of a view.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <returns>The level, or <see langword="null" /> for a schedule and a sheet.</returns>
    public static SampleElement? FindLevel(SampleElement view)
    {
        return IsPlan(view) ? FindLevel(view, GetLevel(view)) : null;
    }

    /// <summary>
    ///     Returns the elevation of a view.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <returns>The elevation in feet, or 0 for a schedule and a sheet.</returns>
    public static double GetElevation(SampleElement view)
    {
        return IsPlan(view) ? SampleGeometry.ToFeet(GetLevel(view).ElevationMeters) : 0;
    }

    /// <summary>
    ///     Finds the template of a view.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <returns>The template, or <see langword="null" /> if the view has none.</returns>
    public static ProjectElement? FindTemplate(SampleElement view)
    {
        var random = view.CreateRandom("ViewTemplateId");

        return IsPlan(view) ? ProjectElement.GetViewTemplate(view.Document, random.Int(0, ProjectElement.ViewTemplateCount - 1)).OrNull(random.Faker, 0.4f) : null;
    }

    /// <summary>
    ///     Finds the level that a plan shows below its elements.
    /// </summary>
    /// <param name="plan">The plan.</param>
    /// <returns>The level, or <see langword="null" /> if the plan shows only its own level.</returns>
    public static SampleElement? FindUnderlay(SampleElement plan)
    {
        var random = plan.CreateRandom("GetUnderlayBaseLevel");

        return FindLevel(plan, random.ArrayElement(BuildingLayout.Levels.ToArray())).OrNull(random.Faker, 0.6f);
    }

    /// <summary>
    ///     Selects the filters of a view.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <returns>The filters.</returns>
    public static IReadOnlyList<ProjectElement> FindFilters(SampleElement view)
    {
        var random = view.CreateRandom("GetFilters");

        return IsPlan(view) ? [.. Enumerable.Range(0, ProjectElement.FilterCount).Where(_ => random.Bool(0.2f)).Select(index => ProjectElement.GetFilter(view.Document, index))] : [];
    }

    /// <summary>
    ///     Creates the box around the building and its wing with a margin for the dimensions.
    /// </summary>
    /// <param name="plan">The plan.</param>
    /// <returns>The box.</returns>
    public static ElementBox CreateCropBox(SampleElement plan)
    {
        var random = plan.CreateRandom("CropBox");
        var elevation = GetLevel(plan).ElevationMeters;
        var wing = BuildingPart.Wing;
        var east = wing.Motion.Apply(new PlanPoint(wing.Width, 0)).X;
        var north = Math.Max(BuildingLayout.Depth, wing.Motion.Apply(new PlanPoint(wing.Width, wing.Depth)).Y);
        var minimum = new SpacePoint(-random.Length(2, 6), -random.Length(2, 6), elevation);
        var maximum = new SpacePoint(east + random.Length(2, 6), north + random.Length(2, 6), elevation + BuildingLayout.StoreyHeight);

        return new ElementBox(minimum, maximum);
    }

    /// <summary>
    ///     Returns the size of a view on paper.
    /// </summary>
    /// <param name="view">The view.</param>
    /// <returns>The width and the height in feet, or 0 for a schedule.</returns>
    public static (double Width, double Height) GetPaperSize(SampleElement view)
    {
        if (view.Category.Identifier is BuiltInCategory.OST_Sheets)
        {
            var format = SheetLayout.GetFormat(view);

            return (SampleGeometry.ToFeet(format.Width / 1000), SampleGeometry.ToFeet(format.Height / 1000));
        }

        var size = IsPlan(view) ? CreateCropBox(view).Size : default;

        return (SampleGeometry.ToFeet(size.X / GetScale(view)), SampleGeometry.ToFeet(size.Y / GetScale(view)));
    }

    /// <summary>
    ///     Selects the revisions of a sheet.
    /// </summary>
    /// <param name="sheet">The sheet.</param>
    /// <returns>The revisions in the order of their numbers.</returns>
    public static IReadOnlyList<ProjectElement> GetRevisions(SampleElement sheet)
    {
        return [.. Enumerable.Range(0, sheet.CreateRandom("GetAllRevisionIds").Int(0, ProjectElement.RevisionCount)).Select(index => ProjectElement.GetRevision(sheet.Document, index))];
    }

    /// <summary>
    ///     Counts the parts of a schedule on the sheets.
    /// </summary>
    /// <param name="schedule">The schedule.</param>
    /// <returns>The number of the parts.</returns>
    public static int GetSegmentCount(SampleElement schedule)
    {
        var random = schedule.CreateRandom("GetSegmentCount");

        return random.Int(2, 3).OrDefault(random.Faker, 0.85f, 1);
    }

    private static bool IsPlan(SampleElement view)
    {
        return view.Category.Identifier is BuiltInCategory.OST_Views;
    }

    private static LevelLayout GetLevel(SampleElement plan)
    {
        return BuildingLayout.Levels[plan.Index % BuildingLayout.Levels.Count];
    }

    private static SampleElement? FindLevel(SampleElement plan, LevelLayout level)
    {
        return plan.Document.GetElements("Levels").FirstOrDefault(element => element.Name == level.Name);
    }
}
