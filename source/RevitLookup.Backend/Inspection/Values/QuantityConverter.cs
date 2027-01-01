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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Backend.Inspection.Values;

/// <summary>
///     Converts the numbers of Revit to the units of a response.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="units">The units of Revit.</param>
/// <param name="document">The document of the object, or <see langword="null" /> if the object has none.</param>
/// <param name="quantityUnitSystem">The unit system that the client requests.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
public sealed class QuantityConverter<TDocument>(IRevitUnits<TDocument> units, TDocument? document, QuantityUnitSystem quantityUnitSystem) where TDocument : class
{
    /// <summary>
    ///     Converts a number with a specification.
    /// </summary>
    /// <param name="value">The number in the internal unit.</param>
    /// <param name="specification">The specification, or <see langword="null" /> if the number has none.</param>
    /// <returns>The number with its unit, or <see langword="null" /> if the number has no unit or isn't finite.</returns>
    public QuantityValue? Convert(double value, object? specification)
    {
        if (specification is null || !IsFinite(value))
        {
            return null;
        }

        var format = units.GetFormat(specification, document, quantityUnitSystem);

        return format.HasUnit ? Convert(value, format) : null;
    }

    /// <summary>
    ///     Converts a number with a known kind.
    /// </summary>
    /// <param name="value">The finite number in the internal unit.</param>
    /// <param name="kind">The kind of the number.</param>
    /// <returns>The number with its unit.</returns>
    public QuantityValue Convert(double value, QuantityKind kind)
    {
        return Convert(value, GetFormat(kind));
    }

    /// <summary>
    ///     Converts the coordinates of a point.
    /// </summary>
    /// <param name="coordinates">The coordinates in feet.</param>
    /// <returns>The coordinates with their unit, or <see langword="null" /> if one of them isn't finite.</returns>
    public IReadOnlyList<QuantityValue>? ConvertCoordinates(params double[] coordinates)
    {
        if (!Array.TrueForAll(coordinates, IsFinite))
        {
            return null;
        }

        var format = GetFormat(QuantityKind.Length);

        return Array.ConvertAll(coordinates, coordinate => Convert(coordinate, format));
    }

    /// <summary>
    ///     Converts the distance between two coordinates.
    /// </summary>
    /// <param name="start">The first coordinate in feet.</param>
    /// <param name="end">The second coordinate in feet.</param>
    /// <returns>The length without the digits that the subtraction changes.</returns>
    public QuantityValue ConvertDistance(double start, double end)
    {
        return Convert(Math.Abs(end - start), GetFormat(QuantityKind.Length), Math.Max(Math.Abs(start), Math.Abs(end)));
    }

    private static QuantityValue Convert(double value, QuantityFormat format, double coordinate = 0)
    {
        var convertedValue = ValueText.RoundDifference(format.Convert.Invoke(value), format.Convert.Invoke(coordinate));

        return new QuantityValue
        {
            Value = convertedValue,
            Unit = format.Unit,
            InternalValue = value,
            Text = format.Format?.Invoke(value) ?? ValueText.FormatQuantity(convertedValue, format.Unit)
        };
    }

    private QuantityFormat GetFormat(QuantityKind kind)
    {
        return units.GetFormat(units.GetSpecification(kind), document, quantityUnitSystem);
    }

    private static bool IsFinite(double value)
    {
        return !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
