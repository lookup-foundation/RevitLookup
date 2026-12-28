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
using RevitLookup.Desktop.Copying;
using RevitLookup.Desktop.Inspector.Details;
using RevitLookup.Desktop.Inspector.Items;

namespace RevitLookup.Desktop.Inspector.Comparison;

/// <summary>
///     Creates the texts of the values of a set for the clipboard.
/// </summary>
/// <param name="comparison">The values of the set.</param>
/// <param name="columns">The members of the table in the order of the columns.</param>
/// <param name="objectReader">The requests to Revit.</param>
internal sealed class ComparisonCopier(ObjectComparison comparison, IReadOnlyList<ComparedRow> columns, ObjectReader objectReader)
{
    /// <summary>
    ///     Creates the text of members.
    /// </summary>
    /// <param name="format">The format.</param>
    /// <param name="members">The members in the order of the lines.</param>
    /// <returns>One line for each member.</returns>
    public static string Create(CopyFormat format, IReadOnlyList<ComparedRow> members)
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
    ///     Creates the text of the values of objects.
    /// </summary>
    /// <param name="rows">The read objects in the order of the lines.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains one line for each object: its name and its values, which are separated by tabs.
    /// </returns>
    public async Task<string> CreateAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        var lines = new List<string>(rows.Count);
        foreach (var row in rows)
        {
            var texts = new List<string> { row.Name };
            foreach (var member in columns)
            {
                texts.Add(await ReadTextAsync(row, member, cancellationToken));
            }

            // A spreadsheet divides the pasted text into cells by the tabs and by the line breaks
            lines.Add(string.Join('\t', texts.Select(text => text.ReplaceLineEndings(" ").Replace('\t', ' '))));
        }

        return CopyText.Join(lines);
    }

    /// <summary>
    ///     Reads the complete text of a value.
    /// </summary>
    /// <param name="row">The read object.</param>
    /// <param name="member">The member.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous reading.
    ///     The task result contains the text, or an empty text if the object has no such value.
    /// </returns>
    public async Task<string> ReadTextAsync(ItemRow row, ComparedRow member, CancellationToken cancellationToken)
    {
        var value = comparison.Find(row.Index, member.Values.Key);
        var text = value?.CompleteText ?? string.Empty;

        // The comparison contains only the start of a long text
        return value?.Member.Value is TextValue { IsCut: true } longText ? await objectReader.ReadTextAsync(row.ObjectId, member.Path, longText.FullLength, cancellationToken) ?? text : text;
    }

    private static string GetText(ComparedRow member)
    {
        return !member.Values.IsDifferent ? member.Values.Shares[0].CompleteText ?? member.Distribution.FormatShare(member.Values.Shares[0]) : string.Join(", ", member.Shares.Select(share => share.Text).Append(member.Summary).Where(text => text.Length > 0));
    }
}
