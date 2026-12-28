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
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Desktop.Inspector.Comparison.Shares;

/// <summary>
///     Identifies equal values of one member.
/// </summary>
/// <param name="State">The state of the member.</param>
/// <param name="ValueType">The kind of the value, or <see langword="null" /> if the member has no value.</param>
/// <param name="Text">The text of the value or of the exception.</param>
internal readonly record struct ValueKey(MemberState State, Type? ValueType, string Text)
{
    /// <summary>
    ///     The number of digits after the point in which equal vectors correspond.
    /// </summary>
    /// <remarks>Revit compares two vectors with the <see href="https://www.revitapidocs.com/2026/72feac6d-3f77-10ea-8ba8-087ab43e76b2.htm">default tolerance</see> 1.0e-09.</remarks>
    private const int CoordinateDigitCount = 9;

    /// <summary>
    ///     Creates a <see cref="ValueKey" /> from a member.
    /// </summary>
    /// <param name="member">The member with its value or its exception.</param>
    /// <returns>The <see cref="ValueKey" />.</returns>
    public static ValueKey Create(InspectedMember member)
    {
        return member switch
        {
            { Value: { } value } => new ValueKey(member.State, value.GetType(), CreateText(value)),
            { Exception: { } exception } => new ValueKey(member.State, ValueType: null, $"{exception.Type}: {exception.Message}"),
            _ => new ValueKey(member.State, ValueType: null, string.Empty)
        };
    }

    private static string CreateText(InspectedValue value)
    {
        return value switch
        {
            NumberValue number => FormatNumber(number.Value),
            QuantityValue quantity => $"{FormatNumber(quantity.Value)} {quantity.Unit}",
            VectorValue vector => $"{FormatCoordinate(vector.X)}, {FormatCoordinate(vector.Y)}, {FormatCoordinate(vector.Z)}",
            _ => value.Text
        };
    }

    // A double has up to 15 digits of precision, and the calculations of Revit change the digits after them
    // https://learn.microsoft.com/dotnet/fundamentals/runtime-libraries/system-double
    private static string FormatNumber(double number)
    {
        return number.ToString("G15", CultureInfo.InvariantCulture);
    }

    private static string FormatCoordinate(double coordinate)
    {
        // The addition replaces a negative zero
        return FormatNumber(Math.Round(coordinate, CoordinateDigitCount) + 0d);
    }
}
