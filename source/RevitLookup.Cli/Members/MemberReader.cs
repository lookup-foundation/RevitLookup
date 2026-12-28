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

using RevitLookup.Cli.Commands;
using RevitLookup.Cli.Model;
using RevitLookup.Cli.Output;
using RevitLookup.Cli.Paths;
using RevitLookup.Contracts.Connections;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Contracts.Inspection.Values;
using StreamJsonRpc;

namespace RevitLookup.Cli.Members;

/// <summary>
///     Reads the members of objects and formats them.
/// </summary>
/// <param name="client">The connection to the add-in.</param>
/// <param name="maxItemCount">The maximum number of items of a list.</param>
/// <param name="style">The names in the messages and the form of the tables.</param>
internal sealed class MemberReader(AddinClient client, int maxItemCount, ResponseStyle style)
{
    /// <summary>
    ///     The maximum number of characters in a cell of a table.
    /// </summary>
    /// <remarks>The value is the width that the <see href="https://github.com/cli/cli/blob/trunk/pkg/iostreams/iostreams.go">GitHub CLI</see> uses if a terminal has no width.</remarks>
    private const int MaxCellLength = 80;

    /// <summary>
    ///     Reads the value at a path.
    /// </summary>
    /// <param name="path">The path with double quotes around the keys.</param>
    /// <param name="documentId">The identifier of the document, or <see langword="null" /> for the active document.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the value.
    /// </returns>
    /// <exception cref="CommandException">The add-in can't read the member.</exception>
    public async Task<PathValue> ReadPathAsync(string path, string? documentId, CancellationToken cancellationToken)
    {
        // Only an object opens by its path. Its owner returns a number or a text
        if (PathText.TrySplit(path, out var ownerPath, out var memberPath) && await FindObjectAsync(ownerPath, documentId, cancellationToken) is { } owner)
        {
            var result = await ReadAsync([owner.ObjectId], [memberPath], int.MaxValue, cancellationToken);
            var member = result[0].Members[0];

            if (!IsMissing(member))
            {
                return CreateValue(path, member);
            }
        }

        var target = await client.Inspection.OpenAsync(new OpenObjectRequest { Path = path, DocumentId = documentId }, cancellationToken);

        return new PathValue(path, target.ObjectId, Value: null);
    }

    /// <summary>
    ///     Opens the objects whose fields the JSON contains.
    /// </summary>
    /// <param name="value">The value at a path.</param>
    /// <param name="documentId">The identifier of the document, or <see langword="null" /> for the active document.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the object, or the first items of a collection.
    /// </returns>
    /// <exception cref="CommandException">The value has no members.</exception>
    public async Task<IReadOnlyList<InspectedObject>> GetObjectsAsync(PathValue value, string? documentId, CancellationToken cancellationToken)
    {
        if (value.ObjectId is null)
        {
            var target = await FindObjectAsync(value.Path, documentId, cancellationToken) ?? throw new CommandException($"'{value.Path}' is a value without members. Remove {style.Fields} to read it.");

            return [target];
        }

        IEnumerable<string> objectIds = [value.ObjectId];

        if (value.Value is CollectionValue)
        {
            var items = await client.Inspection.GetItemsAsync(new GetItemsRequest { ObjectId = value.ObjectId }, cancellationToken);
            objectIds = items.ObjectIds.Take(maxItemCount);
        }

        var result = await client.Inspection.DescribeAsync(new DescribeObjectsRequest { ObjectIds = [..objectIds] }, cancellationToken);

        return result.Objects;
    }

    /// <summary>
    ///     Formats the fields of objects as JSON.
    /// </summary>
    /// <param name="objects">The objects.</param>
    /// <param name="fields">The paths of the members. If the list is empty, the result lists the available members.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains one JSON object for each object, or the path of one member on each line.
    /// </returns>
    /// <exception cref="CommandException">No object has one of the fields.</exception>
    public async Task<string> FormatJsonAsync(IReadOnlyList<InspectedObject> objects, IReadOnlyList<string> fields, CancellationToken cancellationToken)
    {
        if (fields.Count == 0)
        {
            var lists = await Task.WhenAll(objects.Select(target => client.Inspection.GetMembersAsync(new GetMembersRequest { ObjectId = target.ObjectId, Filter = new MemberFilter() }, cancellationToken)));

            return $"{string.Join(Environment.NewLine, lists.SelectMany(static list => list.Members).Select(PathText.CreateMemberPath).Distinct())}{Environment.NewLine}";
        }

        var result = await ReadAsync([..objects.Select(static target => target.ObjectId)], [..fields.Select(InspectionPath.Normalize)], int.MaxValue, cancellationToken);

        for (var i = 0; i < fields.Count; i++)
        {
            if (result.Count > 0 && result.All(target => IsMissing(target.Members[i])))
            {
                throw new CommandException($"The field '{fields[i]}' is unknown. {style.ListFields} to see the fields.");
            }
        }

        var document = JsonText.FormatDocument([..objects.Zip(result, (target, read) => JsonText.FormatObject(fields.Zip(read.Members, static (field, member) => (field, JsonText.FormatMember(member))).Prepend(("$path", JsonText.FormatText(target.Path)))))]);

        return $"{document}{Environment.NewLine}";
    }

    /// <summary>
    ///     Formats a value for a person.
    /// </summary>
    /// <param name="value">The value at a path.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the text of the value, one item of a collection on each line, or the table with the members of an object.
    /// </returns>
    public async Task<string> FormatTextAsync(PathValue value, CancellationToken cancellationToken)
    {
        if (value.Value is CollectionValue { FirstItems: var items })
        {
            return string.Concat(items.Select(static item => $"{item}{Environment.NewLine}"));
        }

        if (value.ObjectId is null)
        {
            return $"{value.Value?.Text}{Environment.NewLine}";
        }

        var result = await ReadAsync([value.ObjectId], memberPaths: null, MaxCellLength, cancellationToken);

        return TextTable.Format(["MEMBER", "TYPE", "VALUE"], result[0].Members.Select(static member => new[] { PathText.CreateMemberPath(member), TypeName.Shorten(member.ReturnType), GetCell(member) }), style.HasAlignedColumns);
    }

    private static PathValue CreateValue(string path, InspectedMember member)
    {
        return member switch
        {
            { Value: ObjectValue { ObjectId: var objectId } value } => new PathValue(path, objectId, value),
            { Value: CollectionValue { ObjectId: var objectId } value } => new PathValue(path, objectId, value),
            { Value: { } value } => new PathValue(path, ObjectId: null, value),
            { Exception: { } exception } => throw new CommandException($"'{path}' failed with {TypeName.Shorten(exception.Type)}: {exception.Message}"),
            { State: MemberState.ArgumentsRequired } => throw new CommandException($"'{path}' requires arguments. Select a method without arguments."),
            { State: MemberState.Deferred } => throw new CommandException($"'{path}' can change the model. Select a member that only reads it."),
            _ => throw new CommandException($"RevitLookup disables '{path}'. Select another member.")
        };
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

    private static bool IsMissing(InspectedMember member)
    {
        return member.Exception?.Type == typeof(MissingMemberException).FullName;
    }

    private async Task<InspectedObject?> FindObjectAsync(string path, string? documentId, CancellationToken cancellationToken)
    {
        try
        {
            return await client.Inspection.OpenAsync(new OpenObjectRequest { Path = path, DocumentId = documentId }, cancellationToken);
        }
        catch (RemoteInvocationException exception) when (exception.DeserializedErrorData is NotFoundError)
        {
            return null;
        }
    }

    private async Task<IReadOnlyList<InspectedMembers>> ReadAsync(IReadOnlyList<string> objectIds, IReadOnlyList<string>? memberPaths, int maxTextLength, CancellationToken cancellationToken)
    {
        var result = await client.Inspection.ReadAsync(new ReadMembersRequest
        {
            ObjectIds = objectIds,
            MemberPaths = memberPaths,
            MaxItemCount = maxItemCount,
            MaxTextLength = maxTextLength,
            TimeLimitMilliseconds = int.MaxValue
        }, cancellationToken);

        return result.Objects;
    }
}
