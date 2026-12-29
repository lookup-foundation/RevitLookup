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
using StreamJsonRpc.Protocol;

namespace RevitLookup.Desktop.Inspector.Items;

/// <summary>
///     Reads objects and shows in the row of an object why Revit didn't return it.
/// </summary>
internal abstract class ItemRowReader : RowReader<ItemRow>
{
    /// <summary>
    ///     Reads the content of rows in one request.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    protected abstract Task ReadContentAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken);

    /// <inheritdoc />
    protected override IEnumerable<ItemRow[]> SplitVisibleRows(ItemRow[] rows, IEnumerable<ItemRow> queue)
    {
        return rows.Length > 0 ? [rows] : [];
    }

    /// <summary>
    ///     Reads the content of rows and finds the objects that Revit can't return.
    /// </summary>
    /// <param name="rows">The rows.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous reading.</returns>
    /// <remarks>Revit rejects the whole request because of one object. The method divides the request until it contains only this object.</remarks>
    protected async Task ReadReadableAsync(IReadOnlyList<ItemRow> rows, CancellationToken cancellationToken)
    {
        try
        {
            await ReadContentAsync(rows, cancellationToken);
        }
        catch (RemoteRpcException exception) when (exception.DeserializedErrorData is ObjectDeletedError or NotFoundError or CommonErrorData)
        {
            if (rows.Count == 1)
            {
                rows[0].Show(exception.DeserializedErrorData is CommonErrorData ? InspectorFailure.Create(exception) : InspectorFailure.ObjectDeleted);
                return;
            }

            var middle = rows.Count / 2;
            await ReadReadableAsync(rows.Take(middle).ToArray(), cancellationToken);
            await ReadReadableAsync(rows.Skip(middle).ToArray(), cancellationToken);
        }
    }
}
