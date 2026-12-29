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

namespace RevitLookup.Playground.Revit.Model.Elements;

/// <summary>
///     Represents a floor.
/// </summary>
/// <param name="document">The document that contains the floor.</param>
/// <param name="category">The category of the floors.</param>
/// <param name="index">The index of the floor.</param>
/// <param name="id">The ID of the floor.</param>
internal sealed class SampleFloor(SampleDocument document, SampleCategory category, int index, long id) : SampleElement(document, category, index, id)
{
    /// <summary>
    ///     Gets the solid of the floor.
    /// </summary>
    public SampleSolid Solid => Geometry!.Solid!;

    /// <summary>
    ///     Gets the thickness of the floor.
    /// </summary>
    public double ThicknessMillimeters => FloorLayout.GetThickness(Name) * 1000;

    /// <summary>
    ///     Gets the direction of the span in the plan in radians.
    /// </summary>
    public double SpanDirection
    {
        get
        {
            var random = CreateRandom("SpanDirectionAngle");

            return SampleGeometry.Round(random.ArrayElement([PlanMotion.QuarterTurn, BuildingPart.Wing.Motion.Angle]).OrDefault(random.Faker, 0.5f));
        }
    }

    /// <inheritdoc />
    protected override Element CreateObject()
    {
        return new Floor(this);
    }
}
