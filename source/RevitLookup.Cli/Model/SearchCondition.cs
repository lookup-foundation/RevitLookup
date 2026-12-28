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

using System.Text.RegularExpressions;

namespace RevitLookup.Cli.Model;

/// <summary>
///     Checks the text of a condition, for example <c>Length &gt; 5000</c>.
/// </summary>
internal static partial class SearchCondition
{
    /// <summary>
    ///     Checks that a condition has a parameter and a sign.
    /// </summary>
    /// <param name="condition">The text of the condition.</param>
    /// <returns>The message about the wrong condition, or <see langword="null" /> if the condition is correct.</returns>
    public static string? GetError(string condition)
    {
        return ConditionPattern.IsMatch(condition) ? null : $"The condition '{condition}' requires a parameter, a sign (= != > >= < <=), and a value, for example \"Length > 5000\".";
    }

    [GeneratedRegex("^[^<>=!]*[^<>=!\\s][^<>=!]*(?:[<>]=?|!?=)")]
    private static partial Regex ConditionPattern { get; }
}
