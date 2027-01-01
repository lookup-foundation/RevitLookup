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

namespace RevitLookup.Backend.Search;

/// <summary>
///     Represents a comparison of a parameter, for example <c>Length &gt; 5000</c>.
/// </summary>
/// <param name="ParameterName">The name of the parameter.</param>
/// <param name="Operator">The comparison.</param>
/// <param name="Value">The text of the value in the units of the project.</param>
internal sealed record ParameterCondition(string ParameterName, ComparisonOperator Operator, string Value)
{
    private static readonly char[] OperatorCharacters = ['<', '>', '=', '!'];

    /// <summary>
    ///     Parses a comparison.
    /// </summary>
    /// <param name="text">The text of the comparison.</param>
    /// <param name="condition">When this method returns, contains the comparison if the text is valid.</param>
    /// <returns><see langword="true" /> if the text is a comparison; otherwise, <see langword="false" />.</returns>
    /// <remarks>The first operator ends the name of the parameter. The value can be empty.</remarks>
    public static bool TryParse(string text, [NotNullWhen(true)] out ParameterCondition? condition)
    {
        condition = null;
        var position = text.IndexOfAny(OperatorCharacters);

        if (position < 0 || ParseOperator(text, position) is not { } comparison)
        {
            return false;
        }

        var parameterName = text[..position].Trim();

        if (parameterName.Length == 0)
        {
            return false;
        }

        condition = new ParameterCondition(parameterName, comparison.Operator, text[(position + comparison.Length)..].Trim());

        return true;
    }

    /// <summary>
    ///     Checks a number.
    /// </summary>
    /// <param name="number">The number in the units of the project.</param>
    /// <param name="accuracy">The smallest difference that the project shows.</param>
    /// <returns><see langword="true" /> if the number meets the condition; otherwise, <see langword="false" />. A condition whose value isn't a number is never met.</returns>
    /// <remarks>
    ///     A conversion from the internal units changes the last digits of a number.
    ///     Two numbers are equal if their difference is at most half of <paramref name="accuracy" />.
    /// </remarks>
    public bool IsMatch(double number, double accuracy)
    {
        if (!double.TryParse(Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var expectedNumber))
        {
            return false;
        }

        return IsMatch(Math.Abs(number - expectedNumber) <= accuracy / 2 ? 0 : number.CompareTo(expectedNumber));
    }

    /// <summary>
    ///     Checks a text.
    /// </summary>
    /// <param name="text">The text of the value as Revit shows it.</param>
    /// <returns><see langword="true" /> if the text meets the condition; otherwise, <see langword="false" />.</returns>
    /// <remarks>The comparison ignores the case.</remarks>
    public bool IsMatch(string text)
    {
        return IsMatch(string.Compare(text, Value, StringComparison.OrdinalIgnoreCase));
    }

    private bool IsMatch(int order)
    {
        return Operator switch
        {
            ComparisonOperator.NotEqual => order != 0,
            ComparisonOperator.Less => order < 0,
            ComparisonOperator.LessOrEqual => order <= 0,
            ComparisonOperator.Greater => order > 0,
            ComparisonOperator.GreaterOrEqual => order >= 0,
            _ => order == 0
        };
    }

    private static (ComparisonOperator Operator, int Length)? ParseOperator(string text, int position)
    {
        var isFollowedByEqualSign = position + 1 < text.Length && text[position + 1] == '=';

        return (text[position], isFollowedByEqualSign) switch
        {
            ('<', true) => (ComparisonOperator.LessOrEqual, 2),
            ('<', false) => (ComparisonOperator.Less, 1),
            ('>', true) => (ComparisonOperator.GreaterOrEqual, 2),
            ('>', false) => (ComparisonOperator.Greater, 1),
            ('!', true) => (ComparisonOperator.NotEqual, 2),
            ('=', _) => (ComparisonOperator.Equal, 1),
            _ => null
        };
    }
}
