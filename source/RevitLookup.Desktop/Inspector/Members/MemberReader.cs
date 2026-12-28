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

using RevitLookup.Contracts.Inspection.Members;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Reads the values of the members of one object.
/// </summary>
/// <param name="objectId">The identifier of the object.</param>
/// <param name="objectReader">The requests to Revit.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <param name="slowMembers">The members that are read after all others.</param>
internal sealed class MemberReader(string objectId, ObjectReader objectReader, OpenObjects openObjects, SlowMembers slowMembers) : RowReader<MemberRow>
{
    /// <summary>
    ///     Sorts rows by the expected time of the reading.
    /// </summary>
    /// <param name="rows">The rows in the order of the list.</param>
    /// <returns>The rows in the order of the reading.</returns>
    /// <remarks>
    ///     A property of .NET returns its value <see href="https://learn.microsoft.com/dotnet/standard/design-guidelines/choosing-between-properties-and-methods">faster than a method</see>.
    /// </remarks>
    public IEnumerable<MemberRow> Sort(IEnumerable<MemberRow> rows)
    {
        return rows.OrderBy(row => slowMembers.Contains(row.Key)).ThenBy(row => row.Key.Kind is MemberKind.Method or MemberKind.Extension);
    }

    /// <inheritdoc />
    protected override async Task ReadAsync(IReadOnlyList<MemberRow> rows, CancellationToken cancellationToken)
    {
        var members = await objectReader.ReadAsync(objectId, rows.Select(row => row.Path).ToArray(), cancellationToken);
        var unusedIds = new List<string>();

        foreach (var (row, member) in rows.Zip(members))
        {
            if (member.State is MemberState.Pending)
            {
                continue;
            }

            if (row.Show(member) is { } unusedId)
            {
                unusedIds.Add(unusedId);
            }

            slowMembers.Record(row.Key, member.ComputationMilliseconds ?? 0);
        }

        openObjects.Release(unusedIds);
    }

    /// <inheritdoc />
    /// <remarks>Each row has a separate request, because Revit returns all values of a request together.</remarks>
    protected override IEnumerable<MemberRow[]> SplitVisibleRows(MemberRow[] rows)
    {
        return Sort(rows).Where(row => !slowMembers.Contains(row.Key)).Select(row => new[] { row });
    }

    /// <inheritdoc />
    /// <remarks>A portion is as large as the visible part of the list.</remarks>
    protected override MemberRow[] SelectNextRows(IEnumerable<MemberRow> rows)
    {
        var portion = rows.TakeWhile(row => !slowMembers.Contains(row.Key)).Take(Math.Max(VisibleRows.Count, 1)).ToArray();

        return portion.Length > 0 ? portion : rows.Take(1).ToArray();
    }
}
