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

using System.Globalization;
using RevitLookup.Backend.Inspection.Values;
using ArgumentException = Autodesk.Revit.Exceptions.ArgumentException;

namespace RevitLookup.Playground.Revit.Model.Units;

/// <summary>
///     Represents the units of a project.
/// </summary>
internal sealed class ProjectUnits
{
    private readonly SampleUnit _area;
    private readonly SampleUnit _length;
    private readonly SampleUnit _volume;

    private ProjectUnits(DisplayUnit displayUnitSystem, SampleUnit length, SampleUnit area, SampleUnit volume)
    {
        DisplayUnitSystem = displayUnitSystem;
        _length = length;
        _area = area;
        _volume = volume;
    }

    /// <summary>
    ///     Gets the units of a metric project.
    /// </summary>
    public static ProjectUnits Metric { get; } = new(DisplayUnit.METRIC, SampleUnit.Millimeters, SampleUnit.SquareMeters, SampleUnit.CubicMeters);

    /// <summary>
    ///     Gets the units of an imperial project.
    /// </summary>
    public static ProjectUnits Imperial { get; } = new(DisplayUnit.IMPERIAL, SampleUnit.FeetFractionalInches, SampleUnit.SquareFeet, SampleUnit.CubicFeet);

    /// <summary>
    ///     Gets the system of the units.
    /// </summary>
    public DisplayUnit DisplayUnitSystem { get; }

    /// <summary>
    ///     Returns the unit of a quantity.
    /// </summary>
    /// <param name="kind">The kind of the quantity.</param>
    /// <returns>The unit.</returns>
    public SampleUnit GetUnit(QuantityKind kind)
    {
        return kind switch
        {
            QuantityKind.Length => _length,
            QuantityKind.Area => _area,
            QuantityKind.Volume => _volume,
            _ => SampleUnit.Degrees
        };
    }

    /// <summary>
    ///     Returns the unit of a type of data.
    /// </summary>
    /// <param name="specTypeId">The type of data in the Revit API.</param>
    /// <returns>The unit.</returns>
    public SampleUnit GetUnit(ForgeTypeId specTypeId)
    {
        return FindKind(specTypeId) is { } kind ? GetUnit(kind) : throw new ArgumentException("specTypeId is not a measurable spec identifier. See UnitUtils.IsMeasurableSpec(ForgeTypeId).");
    }

    /// <summary>
    ///     Finds the kind of the quantities of a type of data.
    /// </summary>
    /// <param name="specTypeId">The type of data in the Revit API.</param>
    /// <returns>The kind, or <see langword="null" /> if the type has no unit.</returns>
    public static QuantityKind? FindKind(ForgeTypeId specTypeId)
    {
        return specTypeId switch
        {
            _ when specTypeId == SpecTypeId.Length => QuantityKind.Length,
            _ when specTypeId == SpecTypeId.Area => QuantityKind.Area,
            _ when specTypeId == SpecTypeId.Volume => QuantityKind.Volume,
            _ when specTypeId == SpecTypeId.Angle => QuantityKind.Angle,
            _ => null
        };
    }

    /// <summary>
    ///     Returns the type of data of a quantity.
    /// </summary>
    /// <param name="kind">The kind of the quantity.</param>
    /// <returns>The type of data in the Revit API.</returns>
    public static ForgeTypeId GetSpec(QuantityKind kind)
    {
        return kind switch
        {
            QuantityKind.Length => SpecTypeId.Length,
            QuantityKind.Area => SpecTypeId.Area,
            QuantityKind.Volume => SpecTypeId.Volume,
            _ => SpecTypeId.Angle
        };
    }

    /// <summary>
    ///     Reads a quantity.
    /// </summary>
    /// <param name="text">The text of a person. A text without a symbol has the unit of the project.</param>
    /// <param name="specTypeId">The type of data in the Revit API.</param>
    /// <param name="value">When this method returns, contains the number in the internal unit of Revit if the text is a number.</param>
    /// <returns><see langword="true" /> if the text is a number; otherwise, <see langword="false" />.</returns>
    public bool TryParse(string text, ForgeTypeId specTypeId, out double value)
    {
        foreach (var unit in new[] { this, Metric, Imperial }.Select(units => units.GetUnit(specTypeId)))
        {
            if (Read(text, unit) is { } number)
            {
                value = unit.ToInternal(number);

                return true;
            }
        }

        value = 0;

        return false;
    }

    private static double? Read(string text, SampleUnit unit)
    {
        var isParsed = unit.Symbol is { } symbol
            ? double.TryParse(text.EndsWith(symbol, StringComparison.Ordinal) ? text[..^symbol.Length] : text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            : FeetInchNotation.TryParse(text, out value);

        return isParsed ? value : null;
    }
}
