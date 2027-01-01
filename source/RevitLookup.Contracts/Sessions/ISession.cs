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

namespace RevitLookup.Contracts.Sessions;

/// <summary>
///     Defines a contract that starts the exchange with Revit and reports its state.
/// </summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ISession
{
    /// <summary>
    ///     An event that is raised when a document opens or closes, when Revit activates another document, when Revit starts or stops processing the requests, and when the theme of Revit or the background of its views changes.
    /// </summary>
    [JsonRpcEvent("session/stateChanged")]
    event EventHandler<SessionState>? StateChanged;

    /// <summary>
    ///     An event that is raised when the units of an open document change.
    /// </summary>
    [JsonRpcEvent("session/unitsChanged")]
    event EventHandler<OpenDocument>? UnitsChanged;

    /// <summary>
    ///     An event that is raised when a person starts a command of RevitLookup in Revit.
    /// </summary>
    [JsonRpcEvent("session/windowRequested")]
    event EventHandler<WindowRequest>? WindowRequested;

    /// <summary>
    ///     Compares the versions of the protocol and describes this Revit.
    /// </summary>
    /// <param name="request">The versions of the client.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous initialization.
    ///     The task result contains the versions, the capabilities, and the open documents of Revit.
    /// </returns>
    /// <remarks>
    ///     The call is the first one of each connection.
    ///     If the major versions of the protocol differ, the call fails with <see cref="Errors.ProtocolMismatchError" />, and the client closes the connection.
    /// </remarks>
    [JsonRpcMethod("initialize")]
    Task<InitializeResult> InitializeAsync(InitializeRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Finds the files that contain the settings of the running Revit.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous operation.
    ///     The task result contains the paths.
    /// </returns>
    /// <remarks>The client reads and changes the files itself.</remarks>
    [JsonRpcMethod("session/getConfiguration")]
    Task<RevitConfiguration> GetConfigurationAsync(CancellationToken cancellationToken);
}
