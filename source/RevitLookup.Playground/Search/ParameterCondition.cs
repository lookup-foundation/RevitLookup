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
using System.Text.RegularExpressions;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Playground.Model.Elements;

namespace RevitLookup.Playground.Search;

/// <summary>
///     Represents a comparison of a parameter, for example <c>Length &gt; 5000</c>.
/// </summary>
/// <param name="ParameterName">The name of the parameter in the language of Revit or in the Revit API.</param>
/// <param name="Operator">The sign between the name and the value.</param>
/// <param name="Value">The text of the value in the units of the project.</param>
internal sealed partial record ParameterCondition(string ParameterName, string Operator, string Value)
{
    /// <summary>
    ///     Parses a comparison.
    /// </summary>
    /// <param name="text">The text of the comparison.</param>
    /// <param name="condition">When this method returns, contains the comparison if the text is valid.</param>
    /// <returns><see langword="true" /> if the text is a comparison; otherwise, <see langword="false" />.</returns>
    public static bool TryParse(string text, [NotNullWhen(true)] out ParameterCondition? condition)
    {
        var match = ConditionPattern.Match(text);
        condition = match.Success ? new ParameterCondition(match.Groups["name"].Value, match.Groups["operator"].Value, match.Groups["value"].Value) : null;

        return condition is not null;
    }

    /// <summary>
    ///     Determines whether an element meets the condition.
    /// </summary>
    /// <param name="element">The element.</param>
    /// <returns><see langword="true" /> if the element has the parameter and its value meets the condition; otherwise, <see langword="false" />.</returns>
    public bool IsMet(SampleElement element)
    {
        if (element.Parameters.FirstOrDefault(parameter => parameter.Name.Equals(ParameterName, StringComparison.OrdinalIgnoreCase) || parameter.BuiltInParameter == ParameterName) is not { } parameter)
        {
            return false;
        }

        if (parameter.Value is InspectedValue and QuantityValue quantity)
        {
            return double.TryParse(Value, NumberStyles.Float, CultureInfo.InvariantCulture, out var number) && Compare(quantity.Value.CompareTo(number));
        }

        return Compare(string.Compare(parameter.ValueText ?? "", Value, StringComparison.OrdinalIgnoreCase));
    }

    private bool Compare(int order)
    {
        return Operator switch
        {
            ">" => order > 0,
            ">=" => order >= 0,
            "<" => order < 0,
            "<=" => order <= 0,
            "!=" => order != 0,
            _ => order == 0
        };
    }

    [GeneratedRegex(@"^\s*(?<name>[^<>=!]+?)\s*(?<operator>>=|<=|!=|=|>|<)\s*(?<value>.*?)\s*$")]
    private static partial Regex ConditionPattern { get; }
}
