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

using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Inspector.Items;

/// <summary>
///     Reads the names and the descriptions of objects.
/// </summary>
/// <param name="objectReader">The requests to Revit.</param>
/// <param name="timeProvider">The clock that measures the responses.</param>
internal sealed class ItemReader(ObjectReader objectReader, TimeProvider timeProvider) : ItemRowReader
{
    private int _portionSize;

    /// <summary>
    ///     Reads rows without content, also the ones that the list doesn't show.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    public async Task ReadUnreadAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        var unreadRows = rows.Where(row => row.IsUnread).ToArray();

        for (var position = 0; position < unreadRows.Length;)
        {
            var portion = SelectNextRows(unreadRows.Skip(position));
            await ReadAsync(portion, cancellationToken);
            position += portion.Length;
        }
    }

    /// <inheritdoc />
    protected override async Task ReadAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        var timer = new ResponseTimer(timeProvider);
        await ReadReadableAsync(rows, portion => ReadContentAsync(portion, timer, cancellationToken));

        // The description of objects has no time limit in Revit, and the number of the objects limits the time
        _portionSize = timer.Elapsed > ObjectReader.PortionTime ? Math.Max(rows.Count / 2, 1) : Math.Max(rows.Count * 2, _portionSize);
    }

    /// <inheritdoc />
    protected override ItemRow[] SelectNextRows(IEnumerable<ItemRow> rows)
    {
        return rows.Take(Math.Max(_portionSize, 1)).ToArray();
    }

    private async Task ReadContentAsync(IReadOnlyList<ItemRow> rows, ResponseTimer timer, CancellationToken cancellationToken)
    {
        var items = await objectReader.DescribeAsync(rows.Select(row => row.ObjectId).ToArray(), cancellationToken, timer);
        foreach (var (row, item) in rows.Zip(items))
        {
            row.Show(item, objectReader.DecimalDigitCount);
        }
    }
}
