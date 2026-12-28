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

namespace RevitLookup.Contracts.Events;

/// <summary>
///     Defines a contract that records the events of Revit.
/// </summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IEvents
{
    /// <summary>
    ///     An event that is raised when Revit raises one of the selected events.
    /// </summary>
    [JsonRpcEvent("events/raised")]
    event EventHandler<RecordedEvent>? Raised;

    /// <summary>
    ///     Reads the names of the events that the Revit API declares.
    /// </summary>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the names.
    /// </returns>
    [JsonRpcMethod("events/getNames")]
    Task<GetEventNamesResult> GetNamesAsync(CancellationToken cancellationToken);

    /// <summary>
    ///     Selects the events that the add-in records.
    /// </summary>
    /// <param name="request">The names of the events.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous subscription.</returns>
    /// <remarks>The names replace the names of the previous call. An empty list stops the recording.</remarks>
    [JsonRpcMethod("events/subscribe")]
    Task SubscribeAsync(SubscribeRequest request, CancellationToken cancellationToken);
}
