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

using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Geometry;

namespace RevitLookup.Playground.Revit.Model.Units;

/// <summary>
///     Represents the units of a project.
/// </summary>
internal sealed class ProjectUnits
{
    private readonly DisplayUnit _area;
    private readonly DisplayUnit _length;
    private readonly DisplayUnit _volume;

    private ProjectUnits(string displayUnitSystem, DisplayUnit length, DisplayUnit area, DisplayUnit volume)
    {
        DisplayUnitSystem = displayUnitSystem;
        _length = length;
        _area = area;
        _volume = volume;
    }

    /// <summary>
    ///     Gets the units of a metric project.
    /// </summary>
    public static ProjectUnits Metric { get; } = new("METRIC", DisplayUnit.Millimeters, DisplayUnit.SquareMeters, DisplayUnit.CubicMeters);

    /// <summary>
    ///     Gets the units of an imperial project.
    /// </summary>
    public static ProjectUnits Imperial { get; } = new("IMPERIAL", DisplayUnit.FeetFractionalInches, DisplayUnit.SquareFeet, DisplayUnit.CubicFeet);

    /// <summary>
    ///     Gets the name of the system in the Revit API.
    /// </summary>
    public string DisplayUnitSystem { get; }

    /// <summary>
    ///     Selects the units of a response.
    /// </summary>
    /// <param name="unitSystem">The units that the client requests.</param>
    /// <param name="document">The document of the object or the active document, or <see langword="null" /> if no document is open.</param>
    /// <returns>The units.</returns>
    public static ProjectUnits Select(UnitSystem unitSystem, SampleDocument? document)
    {
        return unitSystem switch
        {
            UnitSystem.Metric => Metric,
            UnitSystem.Imperial => Imperial,
            _ => document?.Units ?? Metric
        };
    }

    /// <summary>
    ///     Returns the unit of a quantity.
    /// </summary>
    /// <param name="kind">The kind of the quantity.</param>
    /// <returns>The unit.</returns>
    public DisplayUnit GetUnit(QuantityKind kind)
    {
        return kind switch
        {
            QuantityKind.Length => _length,
            QuantityKind.Area => _area,
            QuantityKind.Volume => _volume,
            _ => DisplayUnit.Degrees
        };
    }

    /// <summary>
    ///     Converts a quantity to its value in the contract.
    /// </summary>
    /// <param name="quantity">The quantity.</param>
    /// <returns>The number with its unit and its text.</returns>
    public QuantityValue Convert(SampleQuantity quantity)
    {
        var unit = GetUnit(quantity.Kind);
        var value = unit.FromInternal(quantity.InternalValue);

        return new QuantityValue
        {
            Value = value,
            Unit = unit.Symbol ?? unit.Label,
            InternalValue = quantity.InternalValue,
            Text = unit.Symbol is null ? FeetInchNotation.Format(value) : FormatNumber(value, unit.Symbol)
        };
    }

    /// <summary>
    ///     Converts the coordinates of a point to their values in the contract.
    /// </summary>
    /// <param name="point">The point in feet.</param>
    /// <returns>The three coordinates with their unit, or <see langword="null" /> for a direction.</returns>
    public IReadOnlyList<QuantityValue>? Convert(VectorValue point)
    {
        return SampleGeometry.IsDirection(point) ? null : [ConvertLength(point.X), ConvertLength(point.Y), ConvertLength(point.Z)];

        QuantityValue ConvertLength(double feet) => Convert(new SampleQuantity(feet, QuantityKind.Length));
    }

    /// <summary>
    ///     Reads a quantity.
    /// </summary>
    /// <param name="text">The text of a person. A text without a symbol has the unit of the project.</param>
    /// <param name="kind">The kind of the quantity.</param>
    /// <param name="quantity">When this method returns, contains the quantity if the text is a number.</param>
    /// <returns><see langword="true" /> if the text is a number; otherwise, <see langword="false" />.</returns>
    public bool TryParse(string text, QuantityKind kind, [NotNullWhen(true)] out SampleQuantity? quantity)
    {
        foreach (var unit in new[] { this, Metric, Imperial }.Select(units => units.GetUnit(kind)))
        {
            if (TryParse(text, unit) is { } value)
            {
                quantity = new SampleQuantity(unit.ToInternal(value), kind);

                return true;
            }
        }

        quantity = null;

        return false;
    }

    private static double? TryParse(string text, DisplayUnit unit)
    {
        var isParsed = unit.Symbol is { } symbol
            ? double.TryParse(text.EndsWith(symbol, StringComparison.Ordinal) ? text[..^symbol.Length] : text, NumberStyles.Float, CultureInfo.InvariantCulture, out var value)
            : FeetInchNotation.TryParse(text, out value);

        return isParsed ? value : null;
    }

    // An angle has no space before its sign, as in the add-in
    private static string FormatNumber(double value, string symbol)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{value:G15}{(symbol == "°" ? "" : " ")}{symbol}");
    }
}
