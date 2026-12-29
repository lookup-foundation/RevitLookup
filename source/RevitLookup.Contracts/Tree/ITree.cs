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

namespace RevitLookup.Contracts.Tree;

/// <summary>
///     Defines a contract that reads the tree of a model.
/// </summary>
[JsonRpcContract]
[GenerateShape(IncludeMethods = MethodShapeFlags.PublicInstance)]
public partial interface ITree
{
    /// <summary>
    ///     Reads the first level of the tree.
    /// </summary>
    /// <param name="request">The grouping of the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains all rows of the first level.
    /// </returns>
    [JsonRpcMethod("tree/getRoots")]
    Task<TreeRows> GetRootsAsync(GetRootsRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the children of a branch.
    /// </summary>
    /// <param name="request">The branch and the part of its children.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the requested part of the children.
    /// </returns>
    [JsonRpcMethod("tree/getChildren")]
    Task<TreeRows> GetChildrenAsync(GetChildrenRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Reads the objects of a branch and of all branches below it.
    /// </summary>
    /// <remarks>A row with an object opens this object.</remarks>
    /// <param name="request">The branch.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains all objects of the branch.
    /// </returns>
    [JsonRpcMethod("tree/getObjects")]
    Task<GetObjectsResult> GetObjectsAsync(GetObjectsRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Finds the places of objects in the tree.
    /// </summary>
    /// <param name="request">The objects and the grouping of the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous search operation.
    ///     The task result contains the rows from the first level to the row of each object.
    /// </returns>
    [JsonRpcMethod("tree/getBranches")]
    Task<GetBranchesResult> GetBranchesAsync(GetBranchesRequest request, CancellationToken cancellationToken);

    /// <summary>
    ///     Finds the rows of the whole document that match a text.
    /// </summary>
    /// <param name="request">The text and the part of the result.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous search operation.
    ///     The task result contains the requested part of the matching rows.
    /// </returns>
    [JsonRpcMethod("tree/find")]
    Task<TreeRows> FindAsync(FindRowsRequest request, CancellationToken cancellationToken);
}
