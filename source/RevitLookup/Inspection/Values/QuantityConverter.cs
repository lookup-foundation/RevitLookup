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
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Inspection.Values;

/// <summary>
///     Converts the numbers of the Revit API to the units of a response.
/// </summary>
/// <param name="units">The units.</param>
/// <param name="usedFormats">The collection that receives the settings of each used unit by the identifier of its specification, or <see langword="null" /> if the units never change.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class QuantityConverter(Units units, Dictionary<string, UnitFormat>? usedFormats = null)
{
    /// <summary>
    ///     Converts the number of a parameter.
    /// </summary>
    /// <param name="value">The number in the internal unit.</param>
    /// <param name="definition">The definition of the parameter.</param>
    /// <returns>The number with its unit, or <see langword="null" /> if the parameter has no unit.</returns>
    public QuantityValue? Convert(double value, Definition definition)
    {
        if (RevitValues.GetMeasurableSpec(definition) is not { } specTypeId || double.IsNaN(value) || double.IsInfinity(value))
        {
            return null;
        }

        var options = units.GetFormatOptions(specTypeId);
        var unitTypeId = options.GetUnitTypeId();

        return unitTypeId == UnitTypeId.General || unitTypeId == UnitTypeId.Fixed ? null : Convert(value, specTypeId, options);
    }

    /// <summary>
    ///     Converts a number with a known specification.
    /// </summary>
    /// <param name="value">The finite number in the internal unit.</param>
    /// <param name="specTypeId">The specification, for example <see cref="SpecTypeId.Length" />.</param>
    /// <returns>The number with its unit.</returns>
    public QuantityValue Convert(double value, ForgeTypeId specTypeId)
    {
        return Convert(value, specTypeId, units.GetFormatOptions(specTypeId));
    }

    /// <summary>
    ///     Converts the coordinates of a point.
    /// </summary>
    /// <param name="point">The point in feet.</param>
    /// <returns>The three coordinates with their unit, or <see langword="null" /> for a unit vector and for a coordinate that isn't finite.</returns>
    public IReadOnlyList<QuantityValue>? Convert(XYZ point)
    {
        double[] coordinates = [point.X, point.Y, point.Z];

        if (point.IsUnitLength() || Array.Exists(coordinates, static coordinate => double.IsNaN(coordinate) || double.IsInfinity(coordinate)))
        {
            return null;
        }

        var options = units.GetFormatOptions(SpecTypeId.Length);

        return Array.ConvertAll(coordinates, coordinate => Convert(coordinate, SpecTypeId.Length, options));
    }

    /// <summary>
    ///     Converts the distance between two coordinates.
    /// </summary>
    /// <param name="start">The first coordinate in feet.</param>
    /// <param name="end">The second coordinate in feet.</param>
    /// <returns>The length without the digits that the subtraction changes.</returns>
    public QuantityValue ConvertDistance(double start, double end)
    {
        return Convert(Math.Abs(end - start), SpecTypeId.Length, units.GetFormatOptions(SpecTypeId.Length), Math.Max(Math.Abs(start), Math.Abs(end)));
    }

    private QuantityValue Convert(double value, ForgeTypeId specTypeId, FormatOptions options, double coordinate = 0)
    {
        if (usedFormats?.ContainsKey(specTypeId.TypeId) is false)
        {
            usedFormats.Add(specTypeId.TypeId, UnitFormat.Create(options));
        }

        var unitTypeId = options.GetUnitTypeId();
        var convertedValue = ValueText.RoundDifference(UnitUtils.ConvertFromInternalUnits(value, unitTypeId), UnitUtils.ConvertFromInternalUnits(coordinate, unitTypeId));
        var symbol = GetSymbol(options, unitTypeId);

        return new QuantityValue
        {
            Value = convertedValue,
            Unit = symbol ?? LabelUtils.GetLabelForUnit(unitTypeId),
            InternalValue = value,
            // A unit without a symbol has its own notation, for example feet and fractional inches
            Text = symbol is null ? UnitFormatUtils.Format(units, specTypeId, value, forEditing: false) : ValueText.FormatQuantity(convertedValue, symbol)
        };
    }

    /// <summary>
    ///     Returns the symbol of a unit, also if the document hides it.
    /// </summary>
    private static string? GetSymbol(FormatOptions options, ForgeTypeId unitTypeId)
    {
        var symbolTypeId = options.GetSymbolTypeId();

        if (symbolTypeId.Empty())
        {
            symbolTypeId = FormatOptions.GetValidSymbols(unitTypeId).FirstOrDefault(static validSymbolTypeId => !validSymbolTypeId.Empty());
        }

        return symbolTypeId is null ? null : LabelUtils.GetLabelForSymbol(symbolTypeId);
    }
}
