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

using PolyType;
using StreamJsonRpc;

namespace RevitLookup.Contracts.Background;

/// <summary>
///     Defines a contract that lists the open Revit processes of one version and connects a client to one of them.
/// </summary>
/// <remarks>The background process implements the contract for the add-ins and the command line.</remarks>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ISessionRegistry
{
    /// <summary>
    ///     Registers the Revit that opened the connection.
    /// </summary>
    /// <param name="request">The process, the version, and the open documents of Revit.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous registration.</returns>
    /// <remarks>The next call replaces the documents of this Revit. The registry deletes the Revit when the connection closes.</remarks>
    [JsonRpcMethod("sessions/register")]
    Task RegisterAsync(RegisterSessionRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the open Revit processes.
    /// </summary>
    /// <param name="request">The version of the protocol.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the open Revit processes.
    /// </returns>
    [JsonRpcMethod("sessions/list")]
    Task<ListSessionsResult> ListAsync(ListSessionsRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Connects an add-in to the pipe of a client.
    /// </summary>
    /// <param name="request">The process of Revit and the pipe of the client.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous connect operation.</returns>
    [JsonRpcMethod("sessions/connect")]
    Task ConnectAsync(ConnectSessionRequest request, CancellationToken cancellationToken);
}
