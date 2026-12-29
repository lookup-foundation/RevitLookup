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
using static RevitLookup.Playground.Revit.Model.SampleValues;

namespace RevitLookup.Playground.Revit.Model.Elements.Members;

/// <summary>
///     Creates the values of the members of a floor.
/// </summary>
internal static class FloorValues
{
    /// <summary>
    ///     Finds the value of a member.
    /// </summary>
    /// <param name="floor">The floor.</param>
    /// <param name="memberName">The name of the member.</param>
    /// <returns>The value, or <see langword="null" /> if no rule describes the member.</returns>
    public static SampleValue? Find(SampleFloor floor, string memberName)
    {
        return memberName switch
        {
            "SketchId" => ProjectElement.CreateSketch(floor),
            "SpanDirectionAngle" => GetSpanDirection(floor),
            "GetSpanDirectionSymbolIds" => EmptyCollection,
            "GetSlabShapeEditor" => new SampleObject("Autodesk.Revit.DB.SlabShapeEditor", "SlabShapeEditor"),
            "FindInserts" => EmptyCollection,
            _ => null
        };
    }

    /// <summary>
    ///     Selects the direction of the joists or of the main reinforcement: along the building, across it, or along the wing.
    /// </summary>
    private static double GetSpanDirection(SampleFloor floor)
    {
        var random = floor.CreateRandom("SpanDirectionAngle");

        return Math.Round(random.ArrayElement([PlanMotion.QuarterTurn, BuildingPart.Wing.Motion.Angle]).OrDefault(random.Faker, 0.5f), 10);
    }
}
