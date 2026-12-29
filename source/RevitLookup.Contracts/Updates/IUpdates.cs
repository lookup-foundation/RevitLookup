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

namespace RevitLookup.Contracts.Updates;

/// <summary>
///     Defines a contract that finds, downloads, and installs an update of RevitLookup.
/// </summary>
/// <remarks>
///     <para>The background process implements the contract for all windows of one Revit version. The add-in passes the calls of its window to the background process.</para>
///     <para>Each command starts the work and returns. <see cref="StateChanged" /> reports the progress and the result.</para>
///     <para>A command has no effect if the current state doesn't permit it.</para>
/// </remarks>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IUpdates
{
    /// <summary>
    ///     An event that is raised when the state of the update changes.
    /// </summary>
    [JsonRpcEvent("updates/stateChanged")]
    event EventHandler<UpdateState>? StateChanged;

    /// <summary>
    ///     Reads the state of the update.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the current state.
    /// </returns>
    [JsonRpcMethod("updates/getState")]
    Task<UpdateState> GetStateAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Searches the published releases for an update.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous start of the search.</returns>
    [JsonRpcMethod("updates/check")]
    Task CheckAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Downloads the installer of the update and verifies it.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous start of the download.</returns>
    [JsonRpcMethod("updates/download")]
    Task DownloadAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Requests the installation of the downloaded update.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous request.</returns>
    /// <remarks>The installation starts when the last Revit of this version closes.</remarks>
    [JsonRpcMethod("updates/install")]
    Task InstallAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Cancels the download or the requested installation.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous cancellation.</returns>
    [JsonRpcMethod("updates/cancel")]
    Task CancelAsync(CancellationToken cancellationToken);
}
