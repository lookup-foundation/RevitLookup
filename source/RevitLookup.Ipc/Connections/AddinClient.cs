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
using RevitLookup.Contracts.Editing;
using RevitLookup.Contracts.Events;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Identifiers;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Modules;
using RevitLookup.Contracts.Scripts;
using RevitLookup.Contracts.Search;
using RevitLookup.Contracts.Selection;
using RevitLookup.Contracts.Sessions;
using RevitLookup.Contracts.Tree;
using RevitLookup.Contracts.Updates;
using StreamJsonRpc;

namespace RevitLookup.Ipc.Connections;

/// <summary>
///     Represents the end of a connection in a client of the add-in, for example the window.
/// </summary>
/// <remarks>
///     <para>If the add-in rejects a request, its task fails with <see cref="RemoteInvocationException" />.</para>
///     <para>If the connection closes before the response, the task fails with <see cref="ConnectionLostException" /> or <see cref="IOException" />.</para>
/// </remarks>
public sealed class AddinClient : IDisposable
{
    private readonly JsonRpc _rpc;

    // The generator of StreamJsonRpc replaces Attach only if the type of the receiver is JsonRpc
    private AddinClient(JsonRpc rpc, Task completion)
    {
        _rpc = rpc;
        Session = rpc.Attach<ISession>();
        Tree = rpc.Attach<ITree>();
        Inspection = rpc.Attach<IInspection>();
        Search = rpc.Attach<ISearch>();
        Editing = rpc.Attach<IEditing>();
        Selection = rpc.Attach<ISelection>();
        Geometry = rpc.Attach<IGeometry>();
        Events = rpc.Attach<IEvents>();
        Modules = rpc.Attach<IModules>();
        Identifiers = rpc.Attach<IIdentifiers>();
        Scripts = rpc.Attach<IScripts>();
        Updates = rpc.Attach<IUpdates>();
        Completion = completion;
    }

    /// <summary>
    ///     Gets the handshake, the state of Revit, and the files with its settings.
    /// </summary>
    public ISession Session { get; }

    /// <summary>
    ///     Gets the tree of a document.
    /// </summary>
    public ITree Tree { get; }

    /// <summary>
    ///     Gets the objects, their members, and their commands.
    /// </summary>
    public IInspection Inspection { get; }

    /// <summary>
    ///     Gets the search of elements.
    /// </summary>
    public ISearch Search { get; }

    /// <summary>
    ///     Gets the changes of a model.
    /// </summary>
    public IEditing Editing { get; }

    /// <summary>
    ///     Gets the selection in Revit.
    /// </summary>
    public ISelection Selection { get; }

    /// <summary>
    ///     Gets the shapes in the views of Revit.
    /// </summary>
    public IGeometry Geometry { get; }

    /// <summary>
    ///     Gets the events of Revit.
    /// </summary>
    public IEvents Events { get; }

    /// <summary>
    ///     Gets the modules of the Revit process.
    /// </summary>
    public IModules Modules { get; }

    /// <summary>
    ///     Gets the identifiers of the Revit API.
    /// </summary>
    public IIdentifiers Identifiers { get; }

    /// <summary>
    ///     Gets the run of scripts.
    /// </summary>
    public IScripts Scripts { get; }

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
    /// <param name="stream">The connected pipe, or another duplex stream to the add-in.</param>
    /// <param name="logger">The logger of the connection.</param>
    /// <returns>The open connection before the handshake.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="stream" /> or <paramref name="logger" /> is <see langword="null" />.</exception>
    /// <remarks>The connection disposes the stream.</remarks>
    public static AddinClient Open(Stream stream, ILogger logger)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(logger);

        var rpc = new ContractRpc(stream, logger);
        var client = new AddinClient(rpc, rpc.WaitForCloseAsync());
        rpc.StartListening();

        return client;
    }

    /// <summary>
    ///     Sends the version of this process and receives the state of Revit.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous handshake.
    ///     The task result contains the version, the language, the capabilities, and the open documents of Revit.
    /// </returns>
    /// <remarks>
    ///     A failed handshake closes the connection.
    ///     If the major versions of the protocol differ, <see cref="RemoteRpcException.DeserializedErrorData" /> of the exception is <see cref="Contracts.Errors.ProtocolMismatchError" />.
    /// </remarks>
    public async Task<InitializeResult> InitializeAsync(CancellationToken cancellationToken)
    {
        var request = new InitializeRequest
        {
            ProtocolVersion = ProtocolVersion.Current,
            ProductVersion = ProductVersion.Current
        };

        try
        {
            return await Session.InitializeAsync(request, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            Dispose();
            throw;
        }
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _rpc.Dispose();
    }
}
