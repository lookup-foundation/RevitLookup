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

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the names of the views and the schedules.
/// </summary>
internal static class ViewNames
{
    private static readonly string[] PlanUses = ["Furniture", "Finishes", "Dimensions", "Fire Protection", "Lighting", "Presentation", "Coordination"];
    private static readonly string[] ScheduleSubjects = ["Room Finish Schedule", "Door Schedule", "Window Schedule", "Furniture Schedule", "Wall Schedule", "Plumbing Fixture Schedule", "Lighting Fixture Schedule"];

    /// <summary>
    ///     Returns the name of a plan.
    /// </summary>
    /// <param name="index">The index of the view.</param>
    /// <returns>The name of the level for the first plan of the level, or the name of the level with the use of the plan.</returns>
    public static string GetPlanName(int index)
    {
        var (use, level) = Math.DivRem(index, BuildingLayout.Levels.Count);

        return use == 0 ? BuildingLayout.Levels[level].Name : $"{BuildingLayout.Levels[level].Name} - {PlanUses[use - 1]}";
    }

    /// <summary>
    ///     Returns the name of a schedule.
    /// </summary>
    /// <param name="index">The index of the schedule.</param>
    /// <returns>The subject for a schedule of the building, or the subject with the name of a level.</returns>
    public static string GetScheduleName(int index)
    {
        var (scope, subject) = Math.DivRem(index, ScheduleSubjects.Length);

        return scope == 0 ? ScheduleSubjects[subject] : $"{ScheduleSubjects[subject]} - {BuildingLayout.Levels[scope - 1].Name}";
    }
}
