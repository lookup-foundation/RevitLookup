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
using RevitLookup.Desktop.Inspector.Rows;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Inspector.Members;

/// <summary>
///     Reads the values of the members of one object.
/// </summary>
/// <param name="objectId">The identifier of the object.</param>
/// <param name="objectReader">The requests to Revit.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <param name="memberTimes">The expected times of the members.</param>
internal sealed class MemberReader(string objectId, ObjectReader objectReader, OpenObjects openObjects, MemberTimes memberTimes) : RowReader<MemberRow>
{
    /// <summary>
    ///     The number of the other requests that Revit processes before the window shows an object: the active request of the previous object, the description, and the picture.
    /// </summary>
    private const int OtherRequestCount = 3;

    /// <summary>
    ///     The smallest number of requests after which the window can show an object: the description and the values.
    /// </summary>
    private const int MinRequestCount = 2;

    /// <summary>
    ///     Gets or sets the request for the description of the object, which measures <see cref="MemberTimes.ResponseTime" />.
    /// </summary>
    public Task Description { get; set; } = Task.CompletedTask;

    /// <summary>
    ///     Sorts rows by the expected time of the reading.
    /// </summary>
    /// <param name="rows">The rows in the order of the list.</param>
    /// <returns>The rows in the order of the reading: the fast ones, the ones that Revit hasn't read, and the slow ones from the fastest to the slowest.</returns>
    /// <remarks>
    ///     A property of .NET returns its value <see href="https://learn.microsoft.com/dotnet/standard/design-guidelines/choosing-between-properties-and-methods">faster than a method</see>.
    /// </remarks>
    public IEnumerable<MemberRow> Sort(IEnumerable<MemberRow> rows)
    {
        return rows.OrderBy(row => memberTimes.GetSlowMilliseconds(row.Key)).ThenByDescending(IsFast).ThenBy(row => row.Key.Kind is MemberKind.Method or MemberKind.Extension);
    }

    /// <summary>
    ///     Determines whether Revit reads a row within the time of one request.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <returns><see langword="true" /> if the last reading of the member was fast; otherwise, <see langword="false" />.</returns>
    public bool IsFast(MemberRow row)
    {
        return memberTimes.IsFast(row.Key);
    }

    /// <summary>
    ///     Determines whether a row occupies Revit longer than one request.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <returns><see langword="true" /> if the last reading of the member was slow; otherwise, <see langword="false" />.</returns>
    public bool IsSlow(MemberRow row)
    {
        return memberTimes.IsSlow(row.Key);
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

            memberTimes.Record(row.Key, member.ComputationMilliseconds ?? 0);
        }

        openObjects.Release(unusedIds);
    }

    /// <inheritdoc />
    /// <remarks>
    ///     Each row has a separate request, because Revit returns all values of a request together.
    ///     Only the previous quantities have a common request, because they change together with the units.
    ///     If Revit responds slowly, one request reads several fast rows.
    ///     It also reads the ones of the queue if their values can arrive within <see cref="InspectorViewModel.ReplacementDelay" />.
    /// </remarks>
    protected override IEnumerable<MemberRow[]> SplitVisibleRows(MemberRow[] rows, IEnumerable<MemberRow> queue)
    {
        if (rows.Any(HasOutdatedQuantity))
        {
            var waitingRows = queue.ToArray();
            var quantities = rows.Concat(waitingRows).Where(HasOutdatedQuantity).ToArray();

            return [quantities, .. SplitVisibleRows([.. rows.Except(quantities)], waitingRows.Except(quantities))];
        }

        var hiddenRows = MinRequestCount * memberTimes.ResponseTime < InspectorViewModel.ReplacementDelay ? queue.Where(IsFast) : [];
        var fastRows = Sort(rows.Where(IsFast)).Concat(hiddenRows).ToArray();
        var portions = fastRows.Chunk(GetPortionSize(fastRows.Length)).TakeWhile(portion => portion.Any(rows.Contains));

        return portions.Concat(Sort(rows.Where(row => !IsFast(row) && !IsSlow(row))).Select(row => new[] { row }));
    }

    /// <inheritdoc />
    /// <remarks>A portion contains at least as many rows as the visible part of the list, or a single slow one.</remarks>
    protected override MemberRow[] SelectNextRows(IEnumerable<MemberRow> rows)
    {
        var waitingRows = rows.ToArray();
        var fastRows = waitingRows.TakeWhile(IsFast).ToArray();
        if (fastRows.Length > 0)
        {
            return fastRows.Take(Math.Max(VisibleRows.Count, GetPortionSize(fastRows.Length))).ToArray();
        }

        var portion = waitingRows.TakeWhile(row => !IsSlow(row)).Take(Math.Max(VisibleRows.Count, 1)).ToArray();

        return portion.Length > 0 ? portion : waitingRows.Take(1).ToArray();
    }

    /// <inheritdoc />
    /// <remarks>Revit reads the description before the values, but the responses arrive in any order.</remarks>
    protected override async Task PrepareSelectionAsync()
    {
        await Description.ConfigureAwait(ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing);
    }

    private bool HasOutdatedQuantity(MemberRow row)
    {
        return row.HasOutdatedQuantity && !IsSlow(row);
    }

    /// <summary>
    ///     Finds the smallest portion with which Revit returns fast rows within <see cref="InspectorViewModel.ReplacementDelay" />.
    /// </summary>
    private int GetPortionSize(int rowCount)
    {
        if (memberTimes.ResponseTime <= TimeSpan.Zero)
        {
            return 1;
        }

        var requestCount = InspectorViewModel.ReplacementDelay / memberTimes.ResponseTime - OtherRequestCount;

        return (int)Math.Ceiling(Math.Max(rowCount, 1) / Math.Max(requestCount, 1));
    }
}
