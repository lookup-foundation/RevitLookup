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

using RevitLookup.Cli.Output;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;

namespace RevitLookup.Cli.Members;

/// <summary>
///     Formats members with their values.
/// </summary>
internal static class MemberText
{
    /// <summary>
    ///     The maximum number of characters in a cell of a table.
    /// </summary>
    /// <remarks>The value is the width that the <see href="https://github.com/cli/cli/blob/trunk/pkg/iostreams/iostreams.go">GitHub CLI</see> uses if a terminal has no width.</remarks>
    public const int MaxCellLength = 80;

    /// <summary>
    ///     Formats the members of one object as a table.
    /// </summary>
    /// <param name="members">The members.</param>
    /// <param name="hasAlignedColumns"><see langword="true" /> to align the columns with spaces; <see langword="false" /> to separate them with a tab.</param>
    /// <returns>The path, the type, and the value of one member in each line.</returns>
    public static string FormatTable(IEnumerable<InspectedMember> members, bool hasAlignedColumns)
    {
        return TextTable.Format(["MEMBER", "TYPE", "VALUE"], members.Select(static member => new[] { InspectionPath.CreateMemberPath(member), TypeName.Shorten(member.ReturnType), GetCell(member) }), hasAlignedColumns);
    }

    /// <summary>
    ///     Formats the items of a collection as a table.
    /// </summary>
    /// <param name="items">The items.</param>
    /// <param name="hasAlignedColumns"><see langword="true" /> to align the columns with spaces; <see langword="false" /> to separate them with a tab.</param>
    /// <returns>The path, the name, and the class of one item in each line, or an empty text for a collection without items.</returns>
    public static string FormatItems(IReadOnlyCollection<InspectedObject> items, bool hasAlignedColumns)
    {
        return items.Count == 0 ? string.Empty : TextTable.Format(["PATH", "NAME", "CLASS"], items.Select(static item => new[] { item.Path, item.Name, TypeName.Shorten(item.Type) }), hasAlignedColumns);
    }

    /// <summary>
    ///     Formats the same members of several objects as JSON.
    /// </summary>
    /// <param name="objects">The path of each object, or <see langword="null" /> if no path opens it, the number of its items, or <see langword="null" /> if it isn't a collection, the exception of the call that returns it, or <see langword="null" /> if the call succeeded, and its members in the order of <paramref name="fields" />.</param>
    /// <param name="fields">The names of the fields.</param>
    /// <returns>The array with one object in each line.</returns>
    public static string FormatJson(IEnumerable<(string? Path, int? ItemCount, MemberException? Exception, IReadOnlyList<InspectedMember> Members)> objects, IReadOnlyList<string> fields)
    {
        return $"{InspectionJson.FormatArray([..objects.Select(target => InspectionJson.FormatObject(target.Path, target.ItemCount, target.Exception, fields.Zip(target.Members)))])}{Environment.NewLine}";
    }

    /// <summary>
    ///     Formats the value of a member for a cell of a table.
    /// </summary>
    /// <param name="member">The member. The add-in limits its text to <see cref="MaxCellLength" /> characters.</param>
    /// <returns>The value, the message of the exception, or an empty text if the member has neither.</returns>
    public static string GetCell(InspectedMember member)
    {
        return member switch
        {
            { Value: TextValue { Length: { } length } text } => $"{text.Text}… ({length} characters)",
            { Value: { } value } => value.Text,
            { Exception: { } exception } => exception.Message,
            _ => string.Empty
        };
    }
}
