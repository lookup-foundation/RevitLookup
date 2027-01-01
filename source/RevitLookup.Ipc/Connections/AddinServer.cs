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

#if NET
using System.Diagnostics.CodeAnalysis;
using PolyType;
#endif
using Microsoft.Extensions.Logging;
using RevitLookup.Contracts;
using RevitLookup.Contracts.Sessions;
using StreamJsonRpc;

namespace RevitLookup.Ipc.Connections;

/// <summary>
///     Represents the end of a connection in the add-in, which receives the requests of a client.
/// </summary>
public sealed class AddinServer : IDisposable
{
    private readonly ContractRpc _rpc;
    private readonly HandshakeSession _session;

    private AddinServer(ContractRpc rpc, HandshakeSession session, IDisposable? owner)
    {
        _rpc = rpc;
        _session = session;
        Completion = CompleteAsync(owner);
    }

    /// <summary>
    ///     Gets the task that completes after the handshake.
    /// </summary>
    /// <remarks>
    ///     If the major versions of the protocol differ, the task fails with <see cref="Contracts.Errors.ContractException" />.
    ///     The log of the connection contains the exception of a failed handshake.
    /// </remarks>
    public Task Handshake => _session.Handshake;

    /// <summary>
    ///     Gets the task that completes when either process closes the connection or the connection fails.
    /// </summary>
    public Task Completion { get; }

    /// <summary>
    ///     Opens the connection and starts to receive the requests.
    /// </summary>
    /// <param name="stream">The connected pipe, or another duplex stream to the client.</param>
    /// <param name="contracts">The implementations of the contracts.</param>
    /// <param name="logger">The logger of the connection.</param>
    /// <returns>The open connection.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stream" />, <paramref name="contracts" />, or <paramref name="logger" /> is <see langword="null" />.</exception>
    /// <remarks>The connection disposes the stream. When the connection ends, it disposes <see cref="AddinContracts.Owner" />.</remarks>
    public static AddinServer Open(Stream stream, AddinContracts contracts, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(contracts);
        ArgumentNullException.ThrowIfNull(logger);

        var rpc = new ContractRpc(stream, logger);
        var session = new HandshakeSession(contracts.Session);

        AddContract<ISession>(rpc, session);
        AddContract(rpc, contracts.Tree);
        AddContract(rpc, contracts.Inspection);
        AddContract(rpc, contracts.Search);
        AddContract(rpc, contracts.Editing);
        AddContract(rpc, contracts.Selection);
        AddContract(rpc, contracts.Geometry);
        AddContract(rpc, contracts.Events);
        AddContract(rpc, contracts.Modules);
        AddContract(rpc, contracts.Identifiers);
        AddContract(rpc, contracts.Scripts);
        AddContract(rpc, contracts.Updates);

        var server = new AddinServer(rpc, session, contracts.Owner);
        rpc.StartListening();

        return server;
    }

    /// <inheritdoc />
    /// <remarks>The tokens of the running requests are canceled.</remarks>
    public void Dispose()
    {
        _rpc.Dispose();
    }

    private async Task CompleteAsync(IDisposable? owner)
    {
        await _rpc.WaitForCloseAsync().ConfigureAwait(false);

        owner?.Dispose();
    }

    /// <summary>
    ///     Adds the implementation of a contract to a connection.
    /// </summary>
    /// <typeparam name="TContract">The interface of the contract.</typeparam>
    /// <param name="rpc">The connection before its start.</param>
    /// <param name="implementation">The implementation, or <see langword="null" /> if this process has none.</param>
#if NET
    internal static void AddContract<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicMethods)] TContract>(ContractRpc rpc, TContract? implementation) where TContract : class, IShapeable<TContract>
    {
        if (implementation is not null)
        {
            rpc.AddLocalRpcTarget(RpcTargetMetadata.FromShape<TContract>(), implementation, options: null);
        }
    }
#else
    internal static void AddContract<TContract>(ContractRpc rpc, TContract? implementation) where TContract : class
    {
        if (implementation is not null)
        {
            rpc.AddLocalRpcTarget(RpcTargetMetadata.FromInterface(typeof(TContract)), implementation, options: null);
        }
    }
#endif
}
