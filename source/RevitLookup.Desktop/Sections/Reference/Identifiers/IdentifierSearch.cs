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

namespace RevitLookup.Desktop.Sections.Reference.Identifiers;

/// <summary>
///     Represents the text of a search. An identifier corresponds to it if the name, the label, or the value contains the text.
/// </summary>
/// <param name="text">The text, or several texts with a comma or a semicolon between them.</param>
internal sealed class IdentifierSearch(string text)
{
    private readonly string[] _parts = text.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>
    ///     Gets a value indicating whether each identifier corresponds to the search.
    /// </summary>
    public bool IsEmpty => _parts.Length == 0;

    /// <summary>
    ///     Checks the name of a class.
    /// </summary>
    /// <param name="group">The class.</param>
    /// <returns><see langword="true" /> if the name contains one of the texts; otherwise, <see langword="false" />.</returns>
    public bool Matches(IdentifierGroup group)
    {
        return IsEmpty || _parts.Any(part => Contains(group.Name, part));
    }

    /// <summary>
    ///     Checks an identifier.
    /// </summary>
    /// <param name="row">The identifier.</param>
    /// <returns><see langword="true" /> if the identifier contains one of the texts; otherwise, <see langword="false" />.</returns>
    public bool Matches(IdentifierRow row)
    {
        return IsEmpty || Array.Exists(_parts, part => Contains(row.Name, part) || Contains(row.Label, part) || Contains(row.Value, part) || part.Contains('.') && Contains(row.Code, part));
    }

    private static bool Contains(string? text, string part)
    {
        return text is not null && text.Contains(part, StringComparison.OrdinalIgnoreCase);
    }
}
