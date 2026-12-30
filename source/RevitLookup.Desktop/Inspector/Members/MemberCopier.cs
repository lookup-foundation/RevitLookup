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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Creates the texts of the members of one object for the clipboard.
/// </summary>
/// <param name="owner">The object with the members.</param>
/// <param name="members">All members of the object, first of the base classes and then of its class.</param>
/// <param name="objectReader">The requests to Revit.</param>
/// <param name="session">The session with the open documents.</param>
internal sealed class MemberCopier(CopiedObject owner, IReadOnlyList<MemberRow> members, ObjectReader objectReader, RevitSession session)
{
    /// <summary>
    ///     Selects the identifiers of the objects that members returned.
    /// </summary>
    /// <param name="rows">The members.</param>
    /// <returns>The different identifiers in the order of the members.</returns>
    public static IReadOnlyList<string> GetObjectIds(IReadOnlyList<MemberRow> rows)
    {
        return rows.Select(row => row.Member.Value).Where(value => value is ObjectValue or ImageValue).Select(value => value!.ObjectId!).Distinct().ToArray();
    }

    /// <summary>
    ///     Selects the texts that at least one member has.
    /// </summary>
    /// <param name="rows">The members.</param>
    /// <param name="objects">The objects that the members returned, or an empty list if Revit hasn't described them.</param>
    /// <returns>The texts.</returns>
    public CopyOptions GetOptions(IReadOnlyList<MemberRow> rows, IReadOnlyList<InspectedObject> objects)
    {
        var hasText = rows.Any(row => row.Text is not null);
        var objectCount = GetObjectIds(rows).Count;
        IEnumerable<(CopyFormat Format, bool IsAvailable)> formats =
        [
            (CopyFormat.Value, hasText),
            (CopyFormat.MemberName, true),
            (CopyFormat.NameAndValue, hasText),
            (CopyFormat.Path, rows.Any(row => GetPath(row) is not null)),
            (CopyFormat.Command, rows.Any(row => GetPath(row) is not null)),
            (CopyFormat.Code, rows.Any(row => GetCode(row) is not null)),
            (CopyFormat.Id, objectCount == 0 ? owner.Content.Element is not null : objects.Any(value => value.Element is not null)),
            (CopyFormat.ObjectName, true),
            (CopyFormat.Json, true)
        ];

        return new CopyOptions
        {
            Formats = [..formats.Where(item => item.IsAvailable).Select(item => item.Format)],
            RowCount = rows.Count,
            ObjectCount = Math.Max(objectCount, 1),
            MainFormat = hasText ? CopyFormat.Value : CopyFormat.MemberName
        };
    }

    /// <summary>
    ///     Creates the text of members.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="rows">The members in the order of the lines.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains one line for each member with this text, one terminal command for all members, or a JSON array with the object.
    /// </returns>
    /// <remarks>The ID and the name belong to the objects that the members returned. If the members returned only plain values, they belong to the object with the members.</remarks>
    public async Task<string> CreateAsync(CopyFormat format, IReadOnlyList<MemberRow> rows, CancellationToken cancellationToken)
    {
        switch (format)
        {
            case CopyFormat.Id or CopyFormat.ObjectName:
                return await new ObjectCopier(objectReader).CreateAsync(format, await FindObjectsAsync(rows, cancellationToken), cancellationToken);
            case CopyFormat.Command:
                return TerminalCommand.Create(rows.Select(GetPath).OfType<string>());
            case CopyFormat.Json:
                return InspectionJson.FormatArray([InspectionJson.FormatObject(owner.Path, owner.Content.ItemCount, exception: null, (await ReadMembersAsync(rows, cancellationToken)).Select(member => (member.Path, member)))]);
        }

        var texts = new List<string?>(rows.Count);
        foreach (var row in rows)
        {
            texts.Add(format switch
            {
                CopyFormat.Value => await row.ReadTextAsync(cancellationToken),
                CopyFormat.MemberName => row.Name,
                CopyFormat.NameAndValue when await row.ReadTextAsync(cancellationToken) is { } text => $"{row.Name}: {text}",
                CopyFormat.Path => GetPath(row),
                CopyFormat.Code => GetCode(row)?.Text,
                _ => null
            });
        }

        return CopyText.Join(texts);
    }

    /// <summary>
    ///     Creates the path that opens the value of a member.
    /// </summary>
    /// <param name="row">The member.</param>
    /// <returns>The path, or <see langword="null" /> if the member waits for arguments or Revit finds another member by the same name.</returns>
    public string? GetPath(MemberRow row)
    {
        var isFound = owner.Path is not null && row.Declaration.State is not MemberState.ArgumentsRequired && FindFirst(row) == row;

        return isFound ? $"{owner.Path}.{row.Path}" : null;
    }

    /// <summary>
    ///     Creates the C# expression that returns the value of a member.
    /// </summary>
    /// <param name="row">The member.</param>
    /// <returns>The expression, or <see langword="null" /> if the member has none.</returns>
    public CodeExpression? GetCode(MemberRow row)
    {
        // The name finds only the first of the parameters with the same name
        var isUnknown = row.Declaration is { Kind: MemberKind.Parameter, BuiltInParameter: null, Guid: null } && members.Any(member => member != row && member.IsParameter && member.Name == row.Name);

        return isUnknown ? null : CodeExpression.CreateMember(owner.Code, owner.Content, row.Declaration, isHidden: FindFirst(row) != row);
    }

    // A path of a member contains only a name. Revit prefers the members that an empty filter selects, and then a derived class and a method without parameters
    private MemberRow FindFirst(MemberRow row)
    {
        var candidates = members.Where(member => member.Path == row.Path).ToArray();
        var types = candidates.Select(member => member.Declaration.DeclaringType).Distinct().ToArray();

        return candidates
            .OrderBy(member => member.Declaration is { Kind: MemberKind.Field } or { Attributes.Count: > 0 } or { State: MemberState.ArgumentsRequired or MemberState.Disabled })
            .ThenBy(member => member.Declaration.State is MemberState.ArgumentsRequired)
            .ThenByDescending(member => types.IndexOf(member.Declaration.DeclaringType))
            .ThenBy(member => member.Declaration.Parameters?.Count)
            .First();
    }

    private async Task<IReadOnlyList<CopiedObject>> FindObjectsAsync(IReadOnlyList<MemberRow> rows, CancellationToken cancellationToken)
    {
        var objectIds = GetObjectIds(rows);
        if (objectIds.Count == 0)
        {
            return [owner];
        }

        return [..(await objectReader.DescribeAsync(objectIds, cancellationToken)).Select(value => CopiedObject.Create(value, session))];
    }

    private static async Task<IReadOnlyList<InspectedMember>> ReadMembersAsync(IReadOnlyList<MemberRow> rows, CancellationToken cancellationToken)
    {
        var members = new List<InspectedMember>(rows.Count);
        foreach (var row in rows.DistinctBy(row => row.Path))
        {
            members.Add(row.HasCutText && await row.ReadTextAsync(cancellationToken) is { } text ? row.Member with { Value = new TextValue { Text = text } } : row.Member);
        }

        return members;
    }
}
