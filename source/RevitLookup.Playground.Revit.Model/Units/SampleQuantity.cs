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

namespace RevitLookup.Playground.Revit.Model.Units;

/// <summary>
///     Represents a number with a unit in the document of the emulated Revit.
/// </summary>
/// <param name="InternalValue">The number in the internal unit of Revit.</param>
/// <param name="Kind">The kind of the number.</param>
internal readonly record struct SampleQuantity(double InternalValue, QuantityKind Kind)
{
    /// <summary>
    ///     The number of the digits after the point that the sums of the coordinates don't change.
    /// </summary>
    private const int Digits = 9;

    /// <summary>
    ///     Creates a length.
    /// </summary>
    /// <param name="millimeters">The length in millimeters.</param>
    /// <returns>The length.</returns>
    public static SampleQuantity FromMillimeters(double millimeters)
    {
        return new SampleQuantity(Length.FromMillimeters(Math.Round(millimeters, Digits)).Feet, QuantityKind.Length);
    }

    /// <summary>
    ///     Creates an area.
    /// </summary>
    /// <param name="squareMeters">The area in square meters.</param>
    /// <returns>The area.</returns>
    public static SampleQuantity FromSquareMeters(double squareMeters)
    {
        return new SampleQuantity(Area.FromSquareMeters(Math.Round(squareMeters, Digits)).SquareFeet, QuantityKind.Area);
    }

    /// <summary>
    ///     Creates a volume.
    /// </summary>
    /// <param name="cubicMeters">The volume in cubic meters.</param>
    /// <returns>The volume.</returns>
    public static SampleQuantity FromCubicMeters(double cubicMeters)
    {
        return new SampleQuantity(Volume.FromCubicMeters(Math.Round(cubicMeters, Digits)).CubicFeet, QuantityKind.Volume);
    }
}
