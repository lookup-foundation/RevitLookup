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
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Building;

/// <summary>
///     Represents a rectangular part of the building with its own directions.
/// </summary>
/// <param name="Width">The size along the X axis of the part in meters.</param>
/// <param name="Depth">The size along the Y axis of the part in meters.</param>
/// <param name="Transform">The position of the part in the coordinates of the building.</param>
internal sealed record BuildingPart(double Width, double Depth, PlanTransform Transform)
{
    /// <summary>
    ///     The angle between the wing and the main part in radians. It is 23 degrees.
    /// </summary>
    private const double WingAngle = 23 * Math.PI / 180;

    private const double WingDepth = 2 * BuildingLayout.Bay;

    /// <summary>
    ///     The probability that an element is in the wing. The wing has a quarter of the area of the building.
    /// </summary>
    private const float WingProbability = 0.26f;

    /// <summary>
    ///     Gets the part with the axes of the building.
    /// </summary>
    public static BuildingPart Main { get; } = new(BuildingLayout.Width, BuildingLayout.Depth, new PlanTransform(0, 0, 0));

    /// <summary>
    ///     Gets the wing at the east facade of the main part.
    /// </summary>
    /// <remarks>The corner of the wing touches the facade.</remarks>
    public static BuildingPart Wing { get; } = new(5 * BuildingLayout.Bay, WingDepth, new PlanTransform(WingAngle, BuildingLayout.Width + WingDepth * Math.Sin(WingAngle), BuildingLayout.Bay / 2));

    /// <summary>
    ///     Selects the part of an element.
    /// </summary>
    /// <param name="random">The generator of the element.</param>
    /// <returns>The part.</returns>
    public static BuildingPart Select(Randomizer random)
    {
        return random.Bool(WingProbability) ? Wing : Main;
    }
}
