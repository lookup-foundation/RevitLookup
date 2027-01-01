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
using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Contracts.Inspection;

/// <summary>
///     Reads and creates the texts of the paths to the values of an object.
/// </summary>
public static class InspectionPath
{
    private static readonly Regex SingleQuotedKeyPattern = new(@"\['(?<key>(?:[^'\\]|\\.)*)'\]", RegexOptions.ExplicitCapture);
    private static readonly Regex EscapedCharacterPattern = new(@"\\(?<character>[\\'""])", RegexOptions.ExplicitCapture);

    /// <summary>
    ///     Replaces the single quotes around the keys, because a person writes them inside double quotes.
    /// </summary>
    /// <param name="path">The path, for example <c>850211.Parameters['Mark']</c>.</param>
    /// <returns>The path with double quotes around the keys, which the contracts require.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path" /> is <see langword="null" />.</exception>
    public static string Normalize(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        return SingleQuotedKeyPattern.Replace(path, static match => FormatKey(EscapedCharacterPattern.Replace(match.Groups["key"].Value, "${character}")));
    }

    /// <summary>
    ///     Creates the path from an object to its member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The name of the member. The path of a parameter contains its identifier, which is the same in each language of Revit. A parameter without an identifier has its GUID, if the contract contains it, or its name.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="member" /> is <see langword="null" />.</exception>
    public static string CreateMemberPath(InspectedMember member)
    {
        ArgumentNullException.ThrowIfNull(member);

        return member.Kind is MemberKind.Parameter ? CreateParameterPath(member.BuiltInParameter ?? member.Guid?.ToString() ?? member.Name) : member.Name;
    }

    /// <summary>
    ///     Creates the path from an element to its parameter.
    /// </summary>
    /// <param name="key">The identifier in the enumeration <c>BuiltInParameter</c>, the name, or the GUID of the parameter.</param>
    /// <returns>The path, for example <c>Parameters["CURVE_ELEM_LENGTH"]</c>. A backslash precedes each quotation mark and each backslash of the key.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="key" /> is <see langword="null" />.</exception>
    public static string CreateParameterPath(string key)
    {
        ArgumentNullException.ThrowIfNull(key);

        return $"Parameters{FormatKey(key)}";
    }

    /// <summary>
    ///     Creates the step to an item of a collection from the key of the item.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The key in quotation marks and square brackets, for example <c>["Level 1"]</c>. A backslash precedes each quotation mark and each backslash of the key.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="key" /> is <see langword="null" />.</exception>
    public static string FormatKey(string key)
    {
        ArgumentNullException.ThrowIfNull(key);

        return $"[\"{key.Replace("\\", @"\\").Replace("\"", "\\\"")}\"]";
    }

    /// <summary>
    ///     Parses a key in quotation marks.
    /// </summary>
    /// <param name="key">The key as a path writes it between the brackets, for example <c>"Room 001"</c>.</param>
    /// <returns>The text without the quotation marks around it and the backslashes before its characters.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="key" /> is <see langword="null" />.</exception>
    public static string ParseKey(string key)
    {
        ArgumentNullException.ThrowIfNull(key);

        return EscapedCharacterPattern.Replace(key.Substring(1, key.Length - 2), "${character}");
    }
}
