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
using RevitLookup.Contracts.Background;
using RevitLookup.Contracts.Updates;
using RevitLookup.Ipc.Connections;
using StreamJsonRpc;

namespace RevitLookup.Ipc.Background;

/// <summary>
///     Represents the end of a connection to the background process in the add-in or in the command line.
/// </summary>
/// <remarks>If the background process rejects a request, its task fails with <see cref="RemoteInvocationException" />.</remarks>
public sealed class SessionRegistryClient : IDisposable
{
    private readonly JsonRpc _rpc;

    private SessionRegistryClient(JsonRpc rpc, Task completion)
    {
        _rpc = rpc;
        Sessions = rpc.Attach<ISessionRegistry>();
        Updates = rpc.Attach<IUpdates>();
        Completion = completion;
    }

    /// <summary>
    ///     Gets the registry of the open Revit processes.
    /// </summary>
    public ISessionRegistry Sessions { get; }

    /// <summary>
    ///     Gets the update of RevitLookup.
    /// </summary>
    public IUpdates Updates { get; }

    /// <summary>
    ///     Gets the task that completes when either process closes the connection or the connection fails.
    /// </summary>
    public Task Completion { get; }

    /// <summary>
    ///     Opens the connection.
    /// </summary>
    /// <param name="stream">The connected pipe, or another duplex stream to the background process.</param>
    /// <param name="connector">The connector of the add-in, or <see langword="null" /> in the command line.</param>
    /// <param name="logger">The logger of the connection.</param>
    /// <returns>The open connection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stream" /> or <paramref name="logger" /> is <see langword="null" />.</exception>
    /// <remarks>The connection disposes the stream.</remarks>
    public static SessionRegistryClient Open(Stream stream, IClientConnector? connector, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(logger);

        var rpc = new ContractRpc(stream, logger);
        AddinServer.AddContract(rpc, connector);

        var client = new SessionRegistryClient(rpc, rpc.WaitForCloseAsync());
        rpc.StartListening();

        return client;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _rpc.Dispose();
    }
}
