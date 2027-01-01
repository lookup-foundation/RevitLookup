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

using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Desktop.Inspector.Comparison.Table;
using RevitLookup.Desktop.Inspector.Details.NamedValues;
using RevitLookup.Desktop.Inspector.Items;
using RevitLookup.Desktop.Inspector.Steps;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Objects.Copying;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Creates the texts of the members, the objects, and the values of a set for the clipboard.
/// </summary>
/// <param name="set">The set.</param>
/// <param name="table">The table with the columns.</param>
/// <param name="comparedObjects">The objects of the set with their values.</param>
/// <param name="objectReader">The requests to Revit.</param>
/// <param name="session">The session with the open documents.</param>
internal sealed class ComparisonClipboardFormatter(ItemsTarget set, ObjectTable table, ComparedObjects comparedObjects, ObjectReader objectReader, RevitSession session)
{
    /// <summary>
    ///     Selects the texts that a person can copy from members.
    /// </summary>
    /// <param name="rowCount">The number of the selected rows.</param>
    /// <returns>The texts.</returns>
    public static CopyFormats GetMemberFormats(int rowCount)
    {
        return new CopyFormats { Formats = [CopyFormat.Value, CopyFormat.MemberName, CopyFormat.NameAndValue], RowCount = rowCount, ObjectCount = 0, MainFormat = CopyFormat.Value };
    }

    /// <summary>
    ///     Selects the texts that a person can copy from objects.
    /// </summary>
    /// <param name="rows">The objects.</param>
    /// <returns>The texts.</returns>
    public CopyFormats GetFormats(IReadOnlyList<ItemRow> rows)
    {
        var copyFormats = ObjectClipboardFormatter.GetFormats(CreateObjects(rows));

        return copyFormats with { Formats = [CopyFormat.Value, ..copyFormats.Formats], MainFormat = CopyFormat.Value };
    }

    /// <summary>
    ///     Creates the text of members.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="members">The members in the order of the lines.</param>
    /// <returns>One line for each member.</returns>
    public static string Create(CopyFormat format, IReadOnlyList<ComparedMemberRow> members)
    {
        return CopyText.Join(members.Select(member => format switch
        {
            CopyFormat.Value => GetText(member),
            CopyFormat.MemberName => member.Name,
            CopyFormat.NameAndValue => $"{member.Name}: {GetText(member)}",
            _ => null
        }));
    }

    /// <summary>
    ///     Creates the text of objects.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="rows">The objects in the order of the lines.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains one line for each object, or a JSON array.
    /// </returns>
    /// <remarks>Revit reads the objects without values first.</remarks>
    public async Task<string> CreateAsync(CopyFormat format, IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        await comparedObjects.ReadMissingAsync(rows, cancellationToken);
        var comparison = comparedObjects.NextComparison;

        return format switch
        {
            CopyFormat.Value when rows is [var row] && table.CurrentMember is { } member => await ReadTextAsync(comparison, row, member, cancellationToken),
            CopyFormat.Value => await ReadValuesAsync(comparison, rows, cancellationToken),
            _ => await new ObjectClipboardFormatter(objectReader).CreateAsync(format, CreateObjects(rows), cancellationToken)
        };
    }

    /// <summary>
    ///     Reads the complete texts of the visible columns.
    /// </summary>
    /// <returns>One line for each object: its name and its values, which are separated by tabs.</returns>
    private async Task<string> ReadValuesAsync(ObjectComparison comparison, IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        var columns = table.Columns;
        var lines = new List<string>(rows.Count);
        foreach (var row in rows)
        {
            var texts = new List<string> { row.Item?.CompleteName ?? row.Name };
            foreach (var member in columns)
            {
                texts.Add(await ReadTextAsync(comparison, row, member, cancellationToken));
            }

            lines.Add(string.Join('\t', texts.Select(text => text.ReplaceLineEndings(" ").Replace('\t', ' '))));
        }

        return CopyText.Join(lines);
    }

    private async Task<string> ReadTextAsync(ObjectComparison comparison, ItemRow row, ComparedMemberRow member, CancellationToken cancellationToken)
    {
        var value = comparison.Find(row.Index, member.Values.Key);
        var text = value?.CompleteText ?? string.Empty;

        return value?.Member.Value is TextValue { IsCut: true } longText ? await objectReader.ReadTextAsync(row.ObjectId, member.Path, longText.FullLength, cancellationToken) ?? text : text;
    }

    private IReadOnlyList<CopiedObject> CreateObjects(IReadOnlyList<ItemRow> rows)
    {
        var isCollection = set is CollectionTarget;

        return ItemList.CreateCopiedObjects(rows, session, set.DocumentId, isCollection && set.Path is not null, isCollection ? set.Code : null, collection: null);
    }

    private static string GetText(ComparedMemberRow member)
    {
        return !member.Values.IsDifferent ? member.Values.Frequencies[0].CompleteText ?? member.Distribution.FormatValue(member.Values.Frequencies[0]) : string.Join(", ", member.Segments.Select(segment => segment.Text).Append(member.Summary).Where(text => text.Length > 0));
    }
}
