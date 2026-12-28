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
using System.Text.RegularExpressions;
using RevitLookup.Contracts.Inspection.Members;

namespace RevitLookup.Cli.Paths;

/// <summary>
///     Reads and writes the text of a path, for example <c>850211.Parameters["Mark"]</c>.
/// </summary>
internal static partial class PathText
{
    private const string ParametersMember = "Parameters";

    /// <summary>
    ///     Replaces the single quotes around the keys, because a person writes them inside the double quotes of a shell.
    /// </summary>
    /// <param name="path">The path, for example <c>850211.Parameters['Mark']</c>.</param>
    /// <returns>The path with double quotes around the keys.</returns>
    public static string Normalize(string path)
    {
        return SingleQuotedKeyPattern.Replace(path, "[\"$1\"]");
    }

    /// <summary>
    ///     Splits a path before its last member.
    /// </summary>
    /// <param name="path">The path with double quotes around the keys.</param>
    /// <param name="ownerPath">When this method returns, contains the path of the object with the member.</param>
    /// <param name="memberPath">When this method returns, contains the path from the object to the member.</param>
    /// <returns><see langword="true" /> if the path has a member; otherwise, <see langword="false" />.</returns>
    /// <remarks>A parameter and its collection are one member.</remarks>
    public static bool TrySplit(string path, [NotNullWhen(true)] out string? ownerPath, [NotNullWhen(true)] out string? memberPath)
    {
        var match = LastMemberPattern.Match(path);
        ownerPath = match.Success ? match.Groups["owner"].Value : null;
        memberPath = match.Success ? match.Groups["member"].Value : null;

        return match.Success;
    }

    /// <summary>
    ///     Splits a list of members at its commas.
    /// </summary>
    /// <param name="text">The list, for example <c>WallType.Name,Width</c>.</param>
    /// <returns>The different members in their order.</returns>
    /// <remarks>A comma in the name of a parameter doesn't end the member.</remarks>
    public static IReadOnlyList<string> SplitList(string text)
    {
        return ListItemPattern.Matches(text).Select(static match => match.Value.Trim()).Where(static item => item.Length > 0).Distinct().ToArray();
    }

    /// <summary>
    ///     Creates the path from an element to its parameter.
    /// </summary>
    /// <param name="key">The name, the <c>BuiltInParameter</c>, or the GUID of the parameter.</param>
    /// <returns>The path.</returns>
    public static string CreateParameterPath(string key)
    {
        return $"{ParametersMember}[\"{key}\"]";
    }

    /// <summary>
    ///     Creates the path from an object to its member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The path.</returns>
    public static string CreateMemberPath(InspectedMember member)
    {
        return member.Kind is MemberKind.Parameter ? CreateParameterPath(member.Name) : member.Name;
    }

    [GeneratedRegex(@"\['([^']*)'\]")]
    private static partial Regex SingleQuotedKeyPattern { get; }

    /// <summary>
    ///     Matches the longest owner before a parameter, a member, or an item.
    /// </summary>
    [GeneratedRegex("""^(?<owner>.+?)(?:\.(?<member>Parameters\["[^"]*"\])|\.(?<member>[^."\[\]]+)|(?<member>\["[^"]*"\]|\[\d+\]))$""")]
    private static partial Regex LastMemberPattern { get; }

    [GeneratedRegex("""(?:\[(?:"[^"]*"|'[^']*'|[^\]]*)\]|[^,\[])+""")]
    private static partial Regex ListItemPattern { get; }
}
