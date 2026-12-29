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

using RevitLookup.Backend.Inspection.Values;
using UnitsNet;
using DB = Autodesk.Revit.DB;
using ArgumentException = Autodesk.Revit.Exceptions.ArgumentException;

namespace RevitLookup.Playground.Revit.Model.Units;

/// <summary>
///     Represents a unit of the dialog Project Units.
/// </summary>
/// <param name="UnitTypeId">The identifier in the Revit API.</param>
/// <param name="SymbolTypeId">The symbol after the number, or <see langword="null" /> if the unit has its own notation.</param>
/// <param name="Accuracy">The smallest difference that the user interface of Revit shows.</param>
/// <param name="FromInternal">The function that converts a number from the internal unit of Revit.</param>
/// <param name="ToInternal">The function that converts a number to the internal unit of Revit.</param>
internal sealed record SampleUnit(ForgeTypeId UnitTypeId, ForgeTypeId? SymbolTypeId, double Accuracy, Func<double, double> FromInternal, Func<double, double> ToInternal)
{
    /// <summary>
    ///     Gets the metric unit of the lengths.
    /// </summary>
    public static SampleUnit Millimeters { get; } = new(DB.UnitTypeId.Millimeters, DB.SymbolTypeId.Mm, Accuracy: 0.01, static feet => Length.FromFeet(feet).Millimeters, static millimeters => Length.FromMillimeters(millimeters).Feet);

    /// <summary>
    ///     Gets the metric unit of the areas.
    /// </summary>
    public static SampleUnit SquareMeters { get; } = new(DB.UnitTypeId.SquareMeters, DB.SymbolTypeId.MSup2, Accuracy: 0.01, static squareFeet => Area.FromSquareFeet(squareFeet).SquareMeters, static squareMeters => Area.FromSquareMeters(squareMeters).SquareFeet);

    /// <summary>
    ///     Gets the metric unit of the volumes.
    /// </summary>
    public static SampleUnit CubicMeters { get; } = new(DB.UnitTypeId.CubicMeters, DB.SymbolTypeId.MSup3, Accuracy: 0.01, static cubicFeet => Volume.FromCubicFeet(cubicFeet).CubicMeters, static cubicMeters => Volume.FromCubicMeters(cubicMeters).CubicFeet);

    /// <summary>
    ///     Gets the imperial unit of the lengths.
    /// </summary>
    public static SampleUnit FeetFractionalInches { get; } = new(DB.UnitTypeId.FeetFractionalInches, SymbolTypeId: null, FeetInchNotation.Accuracy, static feet => feet, static feet => feet);

    /// <summary>
    ///     Gets the imperial unit of the areas.
    /// </summary>
    public static SampleUnit SquareFeet { get; } = new(DB.UnitTypeId.SquareFeet, DB.SymbolTypeId.Sf, Accuracy: 0.01, static squareFeet => squareFeet, static squareFeet => squareFeet);

    /// <summary>
    ///     Gets the imperial unit of the volumes.
    /// </summary>
    public static SampleUnit CubicFeet { get; } = new(DB.UnitTypeId.CubicFeet, DB.SymbolTypeId.Cf, Accuracy: 0.01, static cubicFeet => cubicFeet, static cubicFeet => cubicFeet);

    /// <summary>
    ///     Gets the unit of the angles in both systems.
    /// </summary>
    public static SampleUnit Degrees { get; } = new(DB.UnitTypeId.Degrees, DB.SymbolTypeId.Degree, Accuracy: 0.01, static radians => Angle.FromRadians(radians).Degrees, static degrees => Angle.FromDegrees(degrees).Radians);

    /// <summary>
    ///     Gets the symbol after the number, or <see langword="null" /> if the unit has its own notation.
    /// </summary>
    public string? Symbol => SymbolTypeId is null ? null : LabelUtils.GetLabelForSymbol(SymbolTypeId);

    /// <summary>
    ///     Returns the unit with an identifier.
    /// </summary>
    /// <param name="unitTypeId">The identifier in the Revit API.</param>
    /// <returns>The unit.</returns>
    public static SampleUnit Get(ForgeTypeId unitTypeId)
    {
        return Array.Find([Millimeters, SquareMeters, CubicMeters, FeetFractionalInches, SquareFeet, CubicFeet, Degrees], unit => unit.UnitTypeId == unitTypeId)
               ?? throw new ArgumentException("unitTypeId is not a unit identifier. See UnitUtils.IsUnit(ForgeTypeId) and UnitUtils.GetUnitTypeId(DisplayUnitType).");
    }

    /// <summary>
    ///     Creates the text of a number.
    /// </summary>
    /// <param name="internalValue">The number in the internal unit of Revit.</param>
    /// <returns>The number with its symbol.</returns>
    public string Format(double internalValue)
    {
        var value = FromInternal(internalValue);

        return Symbol is { } symbol ? ValueText.FormatQuantity(value, symbol) : FeetInchNotation.Format(value);
    }
}
