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

using Microsoft.Extensions.Logging;
using RevitLookup.Channel.Connections;
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Updates;
using StreamJsonRpc;

namespace RevitLookup.Channel.Background;

/// <summary>
///     Represents the end of a connection in the background process, which receives the requests of an add-in or of the command line.
/// </summary>
public sealed class TableServer : IDisposable
{
    private readonly JsonRpc _rpc;
    private readonly ISessionTable _table;

    // The generator of StreamJsonRpc replaces Attach only if the type of the receiver is JsonRpc
    private TableServer(JsonRpc rpc, Func<IClientConnector, ISessionTable> createTable, Task close)
    {
        _rpc = rpc;
        var connector = rpc.Attach<IClientConnector>();
        _table = createTable.Invoke(connector);
        Completion = CompleteAsync(close);
    }

    /// <summary>
    ///     Gets the task that completes when either process closes the connection or the connection fails.
    /// </summary>
    public Task Completion { get; }

    /// <summary>
    ///     Opens the connection and starts to receive the requests.
    /// </summary>
    /// <param name="stream">The connected pipe, or another duplex stream to the client.</param>
    /// <param name="createTable">The function that creates the table for the connection. Its argument is the connector of the add-in at the other end.</param>
    /// <param name="updates">The update of RevitLookup, or <see langword="null" /> if the process has none.</param>
    /// <param name="logger">The logger of the connection.</param>
    /// <returns>The open connection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stream" />, <paramref name="createTable" />, or <paramref name="logger" /> is <see langword="null" />.</exception>
    /// <remarks>The connection disposes the stream. When the connection ends, it disposes the table if the table implements <see cref="IDisposable" />.</remarks>
    public static TableServer Open(Stream stream, Func<IClientConnector, ISessionTable> createTable, IUpdates? updates, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(createTable);
        ArgumentNullException.ThrowIfNull(logger);

        var rpc = new ContractRpc(stream, logger);
        var server = new TableServer(rpc, createTable, rpc.WaitForCloseAsync());
        AddinServer.AddContract(rpc, server._table);
        AddinServer.AddContract(rpc, updates);
        rpc.StartListening();

        return server;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _rpc.Dispose();
    }

    private async Task CompleteAsync(Task close)
    {
        await close.ConfigureAwait(false);

        (_table as IDisposable)?.Dispose();
    }
}
