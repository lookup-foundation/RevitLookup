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

using UnitsNet;

namespace RevitLookup.Playground.Revit.Model.Units;

/// <summary>
///     Represents a unit of the dialog Project Units.
/// </summary>
/// <param name="Label">The name in the user interface of Revit.</param>
/// <param name="TypeId">The identifier in the Revit API.</param>
/// <param name="Symbol">The symbol after the number, or <see langword="null" /> if the unit has its own notation.</param>
/// <param name="Accuracy">The smallest difference that the user interface of Revit shows.</param>
/// <param name="FromInternal">The function that converts a number from the internal unit of Revit.</param>
/// <param name="ToInternal">The function that converts a number to the internal unit of Revit.</param>
/// <remarks>The <see href="https://github.com/mcneel/rhino.inside-revit/blob/1.x/src/RhinoInside.Revit.External/DB/Schemas/UnitType.Values.cs">list of the units</see> in Rhino.Inside.Revit contains the identifiers.</remarks>
internal sealed record DisplayUnit(string Label, string TypeId, string? Symbol, double Accuracy, Func<double, double> FromInternal, Func<double, double> ToInternal)
{
    /// <summary>
    ///     Gets the metric unit of the lengths.
    /// </summary>
    public static DisplayUnit Millimeters { get; } = new("Millimeters", "autodesk.unit.unit:millimeters-1.0.1", "mm", Accuracy: 0.01, static feet => Length.FromFeet(feet).Millimeters, static millimeters => Length.FromMillimeters(millimeters).Feet);

    /// <summary>
    ///     Gets the metric unit of the areas.
    /// </summary>
    public static DisplayUnit SquareMeters { get; } = new("Square meters", "autodesk.unit.unit:squareMeters-1.0.1", "m²", Accuracy: 0.01, static squareFeet => Area.FromSquareFeet(squareFeet).SquareMeters, static squareMeters => Area.FromSquareMeters(squareMeters).SquareFeet);

    /// <summary>
    ///     Gets the metric unit of the volumes.
    /// </summary>
    public static DisplayUnit CubicMeters { get; } = new("Cubic meters", "autodesk.unit.unit:cubicMeters-1.0.1", "m³", Accuracy: 0.01, static cubicFeet => Volume.FromCubicFeet(cubicFeet).CubicMeters, static cubicMeters => Volume.FromCubicMeters(cubicMeters).CubicFeet);

    /// <summary>
    ///     Gets the imperial unit of the lengths.
    /// </summary>
    public static DisplayUnit FeetFractionalInches { get; } = new("Feet and fractional inches", "autodesk.unit.unit:feetFractionalInches-1.0.0", Symbol: null, FeetInchNotation.Accuracy, static feet => feet, static feet => feet);

    /// <summary>
    ///     Gets the imperial unit of the areas.
    /// </summary>
    public static DisplayUnit SquareFeet { get; } = new("Square feet", "autodesk.unit.unit:squareFeet-1.0.1", "SF", Accuracy: 0.01, static squareFeet => squareFeet, static squareFeet => squareFeet);

    /// <summary>
    ///     Gets the imperial unit of the volumes.
    /// </summary>
    public static DisplayUnit CubicFeet { get; } = new("Cubic feet", "autodesk.unit.unit:cubicFeet-1.0.1", "CF", Accuracy: 0.01, static cubicFeet => cubicFeet, static cubicFeet => cubicFeet);

    /// <summary>
    ///     Gets the unit of the angles in both systems.
    /// </summary>
    public static DisplayUnit Degrees { get; } = new("Degrees", "autodesk.unit.unit:degrees-1.0.1", "°", Accuracy: 0.01, static radians => Angle.FromRadians(radians).Degrees, static degrees => Angle.FromDegrees(degrees).Radians);
}
