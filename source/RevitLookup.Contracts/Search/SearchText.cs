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

namespace RevitLookup.Contracts.Search;

/// <summary>
///     Represents the text of a search in the tree: one name or identifier, or a list of them.
/// </summary>
/// <remarks>
///     <para>A comma, a semicolon, a tab, and a line break separate the values. A copied column of a spreadsheet has a line break after each value.</para>
///     <para>A space separates only the IDs of elements, because a name can contain it.</para>
/// </remarks>
internal sealed class SearchText
{
    private const int GuidLength = 36;
    private const int IfcGuidLength = 22;

    private static readonly char[] Separators = [',', ';', '\t', '\r', '\n'];
    private static readonly char[] IdSeparators = [' ', ..Separators];

    private readonly HashSet<long> _ids = [];
    private readonly HashSet<string> _ifcGuids = [];
    private readonly List<string> _names = [];
    private readonly List<string> _uniqueIds = [];

    private SearchText(string[] values)
    {
        foreach (var value in values)
        {
            if (TryParseId(value, out var id))
            {
                _ids.Add(id);
            }
            else if (IsUniqueId(value))
            {
                _uniqueIds.Add(value);
            }
            else
            {
                _names.Add(value);

                if (IsIfcGuid(value))
                {
                    _ifcGuids.Add(value);
                }
            }
        }

        SingleNumber = _ids.Count == 1 && values.Length == 1 ? values[0] : null;
    }

    /// <summary>
    ///     Gets a value indicating whether a value can be a part of a name.
    /// </summary>
    public bool HasNames => _names.Count > 0 || SingleNumber is not null;

    /// <summary>
    ///     Gets the unique IDs of elements.
    /// </summary>
    public IReadOnlyList<string> UniqueIds => _uniqueIds;

    /// <summary>
    ///     Gets a value indicating whether a value has the format of an IFC GUID.
    /// </summary>
    public bool HasIfcGuids => _ifcGuids.Count > 0;

    /// <summary>
    ///     Gets the number that is the whole text, or <see langword="null" /> for another text.
    /// </summary>
    private string? SingleNumber { get; }

    /// <summary>
    ///     Parses the text that a person entered.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The values of the text.</returns>
    public static SearchText Parse(string text)
    {
        var words = text.Split(IdSeparators, StringSplitOptions.RemoveEmptyEntries);
        var hasOnlyIds = Array.TrueForAll(words, static word => TryParseId(word, out _));

        if (hasOnlyIds)
        {
            return new SearchText(words);
        }

        var values = text.Split(Separators)
            .Select(static value => value.Trim())
            .Where(static value => value.Length > 0);

        return new SearchText([..values]);
    }

    /// <summary>
    ///     Checks whether the text contains an ID.
    /// </summary>
    /// <param name="id">The ID of an element.</param>
    /// <returns><see langword="true" /> if a value is the ID; otherwise, <see langword="false" />.</returns>
    public bool HasId(long id)
    {
        return _ids.Contains(id);
    }

    /// <summary>
    ///     Checks whether the text contains an IFC GUID.
    /// </summary>
    /// <param name="ifcGuid">The IFC GUID of an element.</param>
    /// <returns><see langword="true" /> if a value is the IFC GUID; otherwise, <see langword="false" />.</returns>
    public bool HasIfcGuid(string ifcGuid)
    {
        return _ifcGuids.Contains(ifcGuid);
    }

    /// <summary>
    ///     Checks whether a name contains a value of the text.
    /// </summary>
    /// <param name="name">The name of an object.</param>
    /// <returns><see langword="true" /> if the name contains a value; otherwise, <see langword="false" />.</returns>
    /// <remarks>The comparison ignores the case. A number of a list is only an ID, and a single number is also a part of a name.</remarks>
    public bool MatchesName(string name)
    {
        return MatchesGroup(name) || (SingleNumber is not null && Contains(name, SingleNumber));
    }

    /// <summary>
    ///     Checks whether the name of a group contains a value of the text.
    /// </summary>
    /// <param name="name">The name of a group of objects.</param>
    /// <returns><see langword="true" /> if the name contains a value that isn't a number; otherwise, <see langword="false" />.</returns>
    /// <remarks>The comparison ignores the case.</remarks>
    public bool MatchesGroup(string name)
    {
        foreach (var value in _names)
        {
            if (Contains(name, value))
            {
                return true;
            }
        }

        return false;
    }

    private static bool Contains(string name, string value)
    {
        return name.Contains(value, StringComparison.OrdinalIgnoreCase);
    }

    private static bool TryParseId(string text, out long id)
    {
        return long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out id);
    }

    /// <summary>
    ///     Checks whether a value consists of a GUID, a hyphen, and the hexadecimal ID of an element.
    /// </summary>
    private static bool IsUniqueId(string text)
    {
        return text.Length > GuidLength + 1
               && text[GuidLength] == '-'
               && Guid.TryParseExact(text[..GuidLength], "D", out _)
               && long.TryParse(text[(GuidLength + 1)..], NumberStyles.AllowHexSpecifier, CultureInfo.InvariantCulture, out _);
    }

    /// <summary>
    ///     Checks whether a value has the length and the characters of a <see href="https://technical.buildingsmart.org/resources/ifcimplementationguidance/ifc-guid/">compressed GUID of IFC</see>.
    /// </summary>
    private static bool IsIfcGuid(string text)
    {
        return text.Length == IfcGuidLength && text.All(static character => character is >= '0' and <= '9' or >= 'A' and <= 'Z' or >= 'a' and <= 'z' or '_' or '$');
    }
}
