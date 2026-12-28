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
using RevitLookup.Cli.Paths;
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
        return TextTable.Format(["MEMBER", "TYPE", "VALUE"], members.Select(static member => new[] { PathText.CreateMemberPath(member), TypeName.Shorten(member.ReturnType), GetCell(member) }), hasAlignedColumns);
    }

    /// <summary>
    ///     Formats the same members of several objects as JSON.
    /// </summary>
    /// <param name="objects">The path of each object, or <see langword="null" /> if no path opens it, and the members of the object in the order of <paramref name="fields" />.</param>
    /// <param name="fields">The names of the fields.</param>
    /// <returns>The array with one object in each line.</returns>
    public static string FormatJson(IEnumerable<(string? Path, IReadOnlyList<InspectedMember> Members)> objects, IReadOnlyList<string> fields)
    {
        var document = JsonText.FormatDocument([..objects.Select(target => JsonText.FormatObject([..FormatPath(target.Path), ..fields.Zip(target.Members, static (field, member) => (field, JsonText.FormatMember(member)))]))]);

        return $"{document}{Environment.NewLine}";
    }

    private static (string Name, string Value)[] FormatPath(string? path)
    {
        return path is null ? [] : [("$path", JsonText.FormatText(path))];
    }

    private static string GetCell(InspectedMember member)
    {
        return member switch
        {
            { Value: TextValue { Length: { } length } text } => $"{text.Text}… ({length} characters)",
            { Value: { } value } => value.Text,
            { Exception: { } exception } => exception.Message,
            _ => ""
        };
    }
}
