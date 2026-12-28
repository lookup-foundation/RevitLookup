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

namespace RevitLookup.Contracts.Editing;

/// <summary>
///     Defines a contract that changes a model.
/// </summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface IEditing
{
    /// <summary>
    ///     Assigns new values to parameters and properties in one transaction.
    /// </summary>
    /// <param name="request">The new values.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous write operation.
    ///     The task result contains the values after the transaction.
    /// </returns>
    /// <remarks>If Revit rejects one value, the call fails with <see cref="Errors.RevitRejectedError" />, and the model has the previous values.</remarks>
    [JsonRpcMethod("editing/write")]
    Task<WriteMembersResult> WriteAsync(WriteMembersRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Deletes elements in one transaction.
    /// </summary>
    /// <param name="request">The identifiers of the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous delete operation.
    ///     The task result contains the number of deleted elements.
    /// </returns>
    /// <remarks>If Revit rejects the deletion of one element, the call fails with <see cref="Errors.RevitRejectedError" />, and the model contains all elements.</remarks>
    [JsonRpcMethod("editing/delete")]
    Task<DeleteElementsResult> DeleteAsync(DeleteElementsRequest request, CancellationToken cancellationToken);
}
