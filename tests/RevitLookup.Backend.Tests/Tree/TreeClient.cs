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

using RevitLookup.Backend.Tests.Inspection;
using RevitLookup.Backend.Tests.Inspection.Model;
using RevitLookup.Backend.Tree;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Backend.Tests.Tree;

/// <summary>
///     Represents a connected client of a tree with a fake Revit.
/// </summary>
internal sealed class TreeClient : IDisposable
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="TreeClient" /> class.
    /// </summary>
    public TreeClient()
    {
        Elements = new FakeRevitElements(Connection.Model, Connection.TimeProvider);
        Tree = new RevitTree<SampleDocument>(Connection.Objects, Elements, new FakeEntryPoints());
    }

    /// <summary>
    ///     Gets the connection with the other contracts.
    /// </summary>
    public InspectionClient Connection { get; } = new(SampleDescriptors.Rules);

    /// <summary>
    ///     Gets the active document.
    /// </summary>
    public SampleDocument Document => Connection.Document;

    /// <summary>
    ///     Gets the elements of the documents.
    /// </summary>
    public FakeRevitElements Elements { get; }

    /// <summary>
    ///     Gets the tested tree.
    /// </summary>
    public RevitTree<SampleDocument> Tree { get; }

    /// <summary>
    ///     Reads the first level.
    /// </summary>
    /// <param name="grouping">The grouping of the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the rows.
    /// </returns>
    public async Task<IReadOnlyList<TreeRow>> GetRootsAsync(TreeGrouping grouping, CancellationToken cancellationToken)
    {
        var response = await Connection.CompleteAsync(Tree.GetRootsAsync(new GetRootsRequest { Grouping = grouping }, cancellationToken));

        return response.Rows;
    }

    /// <summary>
    ///     Reads the rows of the active document.
    /// </summary>
    /// <param name="grouping">The grouping of the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the active view and the groups.
    /// </returns>
    public async Task<IReadOnlyList<TreeRow>> GetGroupsAsync(TreeGrouping grouping, CancellationToken cancellationToken)
    {
        var roots = await GetRootsAsync(grouping, cancellationToken);
        var children = await GetChildrenAsync(roots[0], cancellationToken);

        return children.Rows;
    }

    /// <summary>
    ///     Finds the place of an object.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="grouping">The grouping of the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the rows from the first level.
    /// </returns>
    public async Task<IReadOnlyList<BranchRow>> GetBranchAsync(string objectId, TreeGrouping grouping, CancellationToken cancellationToken)
    {
        return (await GetBranchesAsync([objectId], grouping, cancellationToken)).Single().Rows;
    }

    /// <summary>
    ///     Finds the places of objects.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <param name="grouping">The grouping of the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the branch of each object.
    /// </returns>
    public async Task<IReadOnlyList<ObjectBranch>> GetBranchesAsync(IReadOnlyList<string> objectIds, TreeGrouping grouping, CancellationToken cancellationToken)
    {
        var result = await Connection.CompleteAsync(Tree.GetBranchesAsync(new GetBranchesRequest { ObjectIds = objectIds, Grouping = grouping }, cancellationToken));

        return result.Branches;
    }

    /// <summary>
    ///     Reads the rows at the places of a branch.
    /// </summary>
    /// <param name="branch">The places from the first level.</param>
    /// <param name="grouping">The grouping of the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous requests.
    ///     The task result contains the row at each index.
    /// </returns>
    public async Task<IReadOnlyList<TreeRow>> ReadBranchAsync(IReadOnlyList<BranchRow> branch, TreeGrouping grouping, CancellationToken cancellationToken)
    {
        var rows = new List<TreeRow>();

        foreach (var place in branch)
        {
            if (rows.Count == 0)
            {
                var roots = await GetRootsAsync(grouping, cancellationToken);
                rows.Add(roots[place.Index]);
            }
            else
            {
                var children = await GetChildrenAsync(rows[^1], cancellationToken, place.Index, take: 1);
                rows.AddRange(children.Rows);
            }
        }

        return rows;
    }

    /// <summary>
    ///     Reads the children of a row.
    /// </summary>
    /// <param name="row">The row.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="skip">The number of rows before the part.</param>
    /// <param name="take">The maximum number of rows in the part.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the requested part.
    /// </returns>
    public Task<TreeRows> GetChildrenAsync(TreeRow row, CancellationToken cancellationToken, int skip = 0, int take = 100)
    {
        return Connection.CompleteAsync(Tree.GetChildrenAsync(new GetChildrenRequest { RowId = row.RowId, Skip = skip, Take = take }, cancellationToken));
    }

    /// <summary>
    ///     Reads the objects of a branch.
    /// </summary>
    /// <param name="rowId">The identifier of the branch.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the objects and the branches below the requested one.
    /// </returns>
    public Task<GetObjectsResult> GetObjectsAsync(string rowId, CancellationToken cancellationToken)
    {
        return Connection.CompleteAsync(Tree.GetObjectsAsync(new GetObjectsRequest { RowId = rowId }, cancellationToken));
    }

    /// <summary>
    ///     Finds a text.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <param name="skip">The number of rows before the part.</param>
    /// <param name="take">The maximum number of rows in the part.</param>
    /// <returns>
    ///     A task that represents the asynchronous request.
    ///     The task result contains the requested part.
    /// </returns>
    public Task<TreeRows> FindAsync(string text, CancellationToken cancellationToken, int skip = 0, int take = 100)
    {
        return Connection.CompleteAsync(Tree.FindAsync(new FindRowsRequest { Text = text, Skip = skip, Take = take }, cancellationToken));
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Tree.Dispose();
        Connection.Dispose();
    }
}
