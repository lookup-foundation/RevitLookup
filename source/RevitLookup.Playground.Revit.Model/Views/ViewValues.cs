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

using RevitLookup.Playground.Revit.Model.Building;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Views;

/// <summary>
///     Finds the level and the elevation of a view.
/// </summary>
internal static class ViewValues
{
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
        return IsPlan(view) ? GeometryConverter.ToFeet(GetLevel(view).ElevationMeters) : 0;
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
