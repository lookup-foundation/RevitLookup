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
///     Defines a contract that connects the add-in to a new client.
/// </summary>
/// <remarks>The add-in implements the contract for the background process.</remarks>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IClientConnector
{
    /// <summary>
    ///     Connects to the pipe of a client and gives the client the contracts of the add-in.
    /// </summary>
    /// <param name="request">The pipe of the client.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous connect operation.</returns>
    [JsonRpcMethod("client/connect")]
    Task ConnectAsync(ConnectClientRequest request, CancellationToken cancellationToken);
}
