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
using RevitLookup.Desktop.Inspector;
using RevitLookup.Desktop.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Desktop.Events;

/// <summary>
///     Reads the arguments of the events in the list.
/// </summary>
/// <param name="argumentsReader">The requests to Revit.</param>
/// <param name="session">The session with the open documents.</param>
internal sealed class EventReader(EventArgumentsReader argumentsReader, RevitSession session) : RowReader<EventRow>
{
    /// <inheritdoc />
    protected override Task ReadAsync(IReadOnlyList<EventRow> rows, CancellationToken cancellationToken)
    {
        return Task.WhenAll(rows.Select(row => ReadAsync(row, cancellationToken)));
    }

    /// <inheritdoc />
    /// <remarks>Each row has a separate request. If a row scrolls out of view, only its request ends.</remarks>
    protected override IEnumerable<EventRow[]> SplitVisibleRows(EventRow[] rows, IEnumerable<EventRow> queue)
    {
        return rows.Select(row => new[] { row });
    }

    /// <inheritdoc />
    /// <remarks>A portion is as large as the visible part of the list.</remarks>
    protected override EventRow[] SelectNextRows(IEnumerable<EventRow> rows)
    {
        return rows.Take(Math.Max(VisibleRows.Count, 1)).ToArray();
    }

    private async Task ReadAsync(EventRow row, CancellationToken cancellationToken)
    {
        try
        {
            var description = await argumentsReader.DescribeAsync(row.Event.ObjectId, cancellationToken);
            var values = await argumentsReader.ReadAsync(row.Event.ObjectId, row.Arguments.Paths, cancellationToken);

            // Another window can read the same row, and a person can clear the list during the reading
            if (row.IsUnread)
            {
                row.Show(description, values, session.State.Documents is [var document] ? document.Name : null);
            }
            else
            {
                argumentsReader.Release(values);
            }
        }
        catch (RemoteRpcException exception) when (row.IsUnread)
        {
            row.ShowFailure(exception.DeserializedErrorData switch
            {
                ObjectDeletedError or NotFoundError => "Revit released the arguments",
                DocumentClosedError => "The document is closed",
                _ => exception.Message
            });
        }
        catch (RemoteRpcException)
        {
            // Revit has no arguments for a removed row
        }
    }
}
