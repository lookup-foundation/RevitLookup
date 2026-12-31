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

using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Testing.Headless;

namespace RevitLookup.Desktop.Testing.Requests;

/// <summary>
///     Represents the tree of an emulated Revit without a connection between the processes.
/// </summary>
/// <param name="tree">The emulated tree.</param>
/// <param name="requests">The requests of the test.</param>
/// <remarks><see cref="FrameRecorder{TContent}" /> waits for the responses, therefore the clock of the test determines the moment of each one.</remarks>
internal sealed class DirectTree(ITree tree, DirectRequests requests) : ITree
{
    /// <inheritdoc />
    public Task<TreeRows> GetRootsAsync(GetRootsRequest request, CancellationToken cancellationToken)
    {
        return requests.SendAsync(() => tree.GetRootsAsync(request, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task<TreeRows> GetChildrenAsync(GetChildrenRequest request, CancellationToken cancellationToken)
    {
        return requests.SendAsync(() => tree.GetChildrenAsync(request, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task<GetObjectsResult> GetObjectsAsync(GetObjectsRequest request, CancellationToken cancellationToken)
    {
        return requests.SendAsync(() => tree.GetObjectsAsync(request, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task<GetBranchesResult> GetBranchesAsync(GetBranchesRequest request, CancellationToken cancellationToken)
    {
        return requests.SendAsync(() => tree.GetBranchesAsync(request, cancellationToken), cancellationToken);
    }

    /// <inheritdoc />
    public Task<TreeRows> FindAsync(FindRowsRequest request, CancellationToken cancellationToken)
    {
        return requests.SendAsync(() => tree.FindAsync(request, cancellationToken), cancellationToken);
    }
}
