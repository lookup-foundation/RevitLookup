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

namespace RevitLookup.Playground.Model.Elements;

/// <summary>
///     Represents a unit of a parameter.
/// </summary>
/// <param name="Symbol">The symbol after the number.</param>
/// <param name="Label">The name of the unit in the user interface of Revit.</param>
/// <param name="ForgeTypeId">The identifier of the unit in the Revit API.</param>
/// <param name="InternalUnitSize">The size of the internal unit of Revit in this unit.</param>
internal sealed record ParameterUnit(string Symbol, string Label, string ForgeTypeId, double InternalUnitSize)
{
    /// <summary>
    ///     Gets the unit of the lengths.
    /// </summary>
    public static ParameterUnit Millimeter { get; } = new("mm", "Millimeters", "autodesk.unit.unit:millimeters-1.0.1", 304.8);

    /// <summary>
    ///     Gets the unit of the areas.
    /// </summary>
    public static ParameterUnit SquareMeter { get; } = new("m²", "Square meters", "autodesk.unit.unit:squareMeters-1.0.1", 0.09290304);

    /// <summary>
    ///     Gets the unit of the volumes.
    /// </summary>
    public static ParameterUnit CubicMeter { get; } = new("m³", "Cubic meters", "autodesk.unit.unit:cubicMeters-1.0.1", 0.028316846592);
}
