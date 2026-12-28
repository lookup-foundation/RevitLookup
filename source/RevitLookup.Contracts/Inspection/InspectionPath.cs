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

namespace RevitLookup.Contracts.Inspection;

/// <summary>
///     Reads the text of a path that a person wrote.
/// </summary>
public static class InspectionPath
{
    private static readonly Regex SingleQuotedKeyPattern = new(@"\['([^']*)'\]");

    /// <summary>
    ///     Replaces the single quotes around the keys, because a person writes them inside double quotes.
    /// </summary>
    /// <param name="path">The path, for example <c>850211.Parameters['Mark']</c>.</param>
    /// <returns>The path with double quotes around the keys, which the contracts require.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path" /> is <see langword="null" />.</exception>
    public static string Normalize(string path)
    {
        ArgumentNullException.ThrowIfNull(path);

        return SingleQuotedKeyPattern.Replace(path, "[\"$1\"]");
    }
}
