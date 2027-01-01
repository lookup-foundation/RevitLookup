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

namespace RevitLookup.Desktop.Inspector.Rows;

/// <summary>
///     Represents the noun after the number of the rows of one kind.
/// </summary>
/// <param name="singular">The noun for one row.</param>
/// <param name="plural">The noun for several rows.</param>
internal sealed class RowNoun(string singular, string plural)
{
    /// <summary>
    ///     The noun for the objects of a collection.
    /// </summary>
    public static readonly RowNoun Item = new("item", "items");

    /// <summary>
    ///     The noun for the values of a member for several arguments.
    /// </summary>
    public static readonly RowNoun Variant = new("variant", "variants");

    /// <summary>
    ///     The noun for the members of a class, and for members together with parameters.
    /// </summary>
    public static readonly RowNoun Member = new("member", "members");

    /// <summary>
    ///     The noun for parameters.
    /// </summary>
    public static readonly RowNoun Parameter = new("parameter", "parameters");

    /// <summary>
    ///     Gets the noun for several rows.
    /// </summary>
    public string Plural => plural;

    /// <summary>
    ///     Finds the noun for rows.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <returns>The noun of all rows, or <see cref="Member" /> if the rows have different nouns.</returns>
    public static RowNoun Find(IEnumerable<InspectorRow> rows)
    {
        return rows.Select(static row => row.Noun).Distinct().ToArray() is [var noun] ? noun : Member;
    }

    /// <summary>
    ///     Creates the text with the number of the rows.
    /// </summary>
    /// <param name="count">The number of the rows.</param>
    /// <returns>The text, for example <c>1 item</c> or <c>1,204 items</c>.</returns>
    public string Format(int count)
    {
        return string.Create(CultureInfo.InvariantCulture, $"{count:N0} {(count == 1 ? singular : plural)}");
    }
}
