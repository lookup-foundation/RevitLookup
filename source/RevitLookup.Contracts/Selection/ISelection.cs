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

namespace RevitLookup.Contracts.Selection;

/// <summary>
///     Defines a contract that reads and changes the selection in Revit.
/// </summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ISelection
{
    /// <summary>
    ///     An event that is raised when the selection in Revit changes.
    /// </summary>
    [JsonRpcEvent("selection/changed")]
    event EventHandler<SelectionState>? Changed;

    /// <summary>
    ///     Selects objects in Revit.
    /// </summary>
    /// <param name="request">The identifiers of the objects.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous selection.</returns>
    [JsonRpcMethod("selection/select")]
    Task SelectAsync(SelectObjectsRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Moves the active view of Revit to objects.
    /// </summary>
    /// <param name="request">The identifiers of the objects.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>A task that represents the asynchronous operation.</returns>
    [JsonRpcMethod("selection/show")]
    Task ShowAsync(ShowObjectsRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Waits until the person picks an object in a view of Revit.
    /// </summary>
    /// <param name="request">The kind of the object.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous pick.
    ///     The task result contains the picked object.
    /// </returns>
    /// <remarks>The cancellation of the token ends the pick in Revit.</remarks>
    [JsonRpcMethod("selection/pick")]
    Task<PickObjectResult> PickAsync(PickObjectRequest request, CancellationToken cancellationToken);
}
