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

using RevitLookup.Contracts.Errors;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Inspector.Items;

/// <summary>
///     Reads the names and the descriptions of objects.
/// </summary>
/// <param name="objectReader">The requests to Revit.</param>
/// <param name="timeProvider">The clock that measures the responses.</param>
internal sealed class ItemReader(ObjectReader objectReader, TimeProvider timeProvider) : RowReader<ItemRow>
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
        var startTimestamp = timeProvider.GetTimestamp();
        await ReadExistingAsync(rows, cancellationToken);

        // The description of objects has no time limit in Revit, and the number of the objects limits the time
        _portionSize = timeProvider.GetElapsedTime(startTimestamp) > ObjectReader.PortionTime ? Math.Max(rows.Count / 2, 1) : Math.Max(rows.Count * 2, _portionSize);
    }

    /// <inheritdoc />
    protected override IEnumerable<ItemRow[]> SplitVisibleRows(ItemRow[] rows, IEnumerable<ItemRow> queue)
    {
        return rows.Length > 0 ? [rows] : [];
    }

    /// <inheritdoc />
    protected override ItemRow[] SelectNextRows(IEnumerable<ItemRow> rows)
    {
        return rows.Take(Math.Max(_portionSize, 1)).ToArray();
    }

    // Revit rejects the whole request if one object is deleted
    private async Task ReadExistingAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        try
        {
            var items = await objectReader.DescribeAsync(rows.Select(row => row.ObjectId).ToArray(), cancellationToken);
            foreach (var (row, item) in rows.Zip(items))
            {
                row.Show(item);
            }
        }
        catch (RemoteRpcException exception) when (exception.DeserializedErrorData is ObjectDeletedError or NotFoundError)
        {
            if (rows.Count == 1)
            {
                rows[0].ShowDeleted();
                return;
            }

            var middle = rows.Count / 2;
            await ReadExistingAsync(rows.Take(middle).ToArray(), cancellationToken);
            await ReadExistingAsync(rows.Skip(middle).ToArray(), cancellationToken);
        }
    }
}
