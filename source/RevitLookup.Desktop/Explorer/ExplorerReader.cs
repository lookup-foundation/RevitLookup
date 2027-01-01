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

using Microsoft.Extensions.DependencyInjection;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Explorer.Rows;
using RevitLookup.Desktop.Inspector.Paths;
using RevitLookup.Desktop.Objects;
using RevitLookup.Desktop.Sections;
using RevitLookup.Desktop.Sessions;
using RevitLookup.Desktop.Windows;
using StreamJsonRpc;
using StreamJsonRpc.Protocol;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Reads the rows and the objects of one section from Revit.
/// </summary>
/// <param name="section">The section with the tree.</param>
/// <param name="document">The document of the window, whose row is the first one.</param>
/// <param name="tree">The contract that reads the rows.</param>
/// <param name="descriptions">The descriptions of the objects.</param>
/// <param name="requests">The requests of the tree.</param>
/// <param name="openObjects">The objects that the windows opened.</param>
/// <remarks>The caller owns the objects of the returned rows.</remarks>
internal sealed class ExplorerReader([FromKeyedServices] ExplorerSection section, WindowDocument document, ITree tree, ObjectDescriptions descriptions, [FromKeyedServices] RevitRequests requests, OpenObjects openObjects)
{
    /// <summary>
    ///     The number of rows or objects in one request.
    /// </summary>
    public const int PageSize = 100;

    /// <summary>
    ///     The path of the running Revit.
    /// </summary>
    private const string RevitPath = "Revit";

    /// <summary>
    ///     Returns the start of the page that contains a row.
    /// </summary>
    /// <param name="index">The place of the row among all rows of its level.</param>
    /// <returns>The number of rows before the page.</returns>
    public static int GetPageStart(int index)
    {
        return index / PageSize * PageSize;
    }

    /// <summary>
    ///     Creates the instance that collects pages before the tree shows them.
    /// </summary>
    /// <returns>The empty instance. The caller disposes it.</returns>
    public PendingPages CreatePages()
    {
        return new PendingPages(this, openObjects);
    }

    /// <summary>
    ///     Reads all rows of the first level.
    /// </summary>
    /// <param name="grouping">The property that groups the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the rows of the section. The document of the window precedes the other ones, which have the order of Revit.
    /// </returns>
    public async Task<TreeRows> ReadRootsAsync(TreeGrouping grouping, CancellationToken cancellationToken)
    {
        var page = await ReadPageAsync(token => tree.GetRootsAsync(new GetRootsRequest { Grouping = grouping }, token), cancellationToken);
        var rows = await SelectRowsAsync(page.Rows, cancellationToken);

        return new TreeRows { Rows = rows, Skip = 0, TotalCount = rows.Count };
    }

    /// <summary>
    ///     Reads a page of a branch.
    /// </summary>
    /// <param name="rowId">The identifier of the branch.</param>
    /// <param name="skip">The number of rows before the page.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the page, which is empty if the model doesn't contain the branch.
    /// </returns>
    public async Task<TreeRows> ReadChildrenAsync(string rowId, int skip, CancellationToken cancellationToken)
    {
        try
        {
            return await ReadPageAsync(token => tree.GetChildrenAsync(new GetChildrenRequest { RowId = rowId, Skip = skip, Take = PageSize }, token), cancellationToken);
        }
        catch (RemoteRpcException exception) when (IsMissing(exception))
        {
            return new TreeRows { Rows = [], Skip = 0, TotalCount = 0 };
        }
    }

    /// <summary>
    ///     Determines whether a branch has rows.
    /// </summary>
    /// <param name="rowId">The identifier of the branch.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result is <see langword="false" /> if the branch is empty or the model doesn't contain it; otherwise, <see langword="true" />.
    /// </returns>
    public async Task<bool> HasChildrenAsync(string rowId, CancellationToken cancellationToken)
    {
        var page = await ReadChildrenAsync(rowId, skip: 0, cancellationToken);
        openObjects.Release(GetObjectIds(page.Rows));

        return page.TotalCount > 0;
    }

    /// <summary>
    ///     Reads the objects of branches.
    /// </summary>
    /// <param name="rows">The rows of the branches. A row with an object represents only this object.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the objects of all rows. The caller releases them from <see cref="OpenObjects" />.
    /// </returns>
    public async Task<ExplorerBranch> ReadBranchAsync(IReadOnlyList<TreeRow> rows, CancellationToken cancellationToken)
    {
        var objectIds = new List<string>();
        var groups = new List<ObjectGroup>();

        try
        {
            foreach (var row in rows.OrderBy(row => row.ObjectId is not null))
            {
                var result = await ReadObjectsAsync(row, cancellationToken);
                objectIds.AddRange(result.ObjectIds);

                if (rows.Count == 1)
                {
                    groups.AddRange(result.Groups);
                }
                else if (row.ObjectId is null)
                {
                    groups.Add(new ObjectGroup { RowId = row.RowId, Name = row.Name, ObjectCount = result.ObjectIds.Count });
                }
            }
        }
        catch
        {
            openObjects.Release(objectIds);
            throw;
        }

        return new ExplorerBranch { RowIds = [..rows.Select(row => row.RowId)], Name = rows is [var singleRow] ? singleRow.Name : null, ObjectIds = objectIds, Groups = groups };
    }

    private async Task<GetObjectsResult> ReadObjectsAsync(TreeRow row, CancellationToken cancellationToken)
    {
        var result = new GetObjectsResult { ObjectIds = row.ObjectId is { } objectId ? [objectId] : [], Groups = [] };

        if (row.ObjectId is null)
        {
            try
            {
                result = await requests.SendAsync(token => tree.GetObjectsAsync(new GetObjectsRequest { RowId = row.RowId }, token), cancellationToken);
            }
            catch (RemoteRpcException exception) when (IsMissing(exception))
            {
                return result;
            }
        }

        openObjects.Add(result.ObjectIds);

        if (cancellationToken.IsCancellationRequested)
        {
            openObjects.Release(result.ObjectIds);
            cancellationToken.ThrowIfCancellationRequested();
        }

        return result;
    }

    /// <summary>
    ///     Finds the places of objects in the tree.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <param name="grouping">The property that groups the elements.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous search operation.
    ///     The task result contains the rows from the first level to the row of each object or of its owner. If the tree has no such row, the branch is empty.
    /// </returns>
    public async Task<IReadOnlyList<ObjectBranch>> FindBranchesAsync(IReadOnlyList<string> objectIds, TreeGrouping grouping, CancellationToken cancellationToken)
    {
        try
        {
            var result = await requests.SendAsync(token => tree.GetBranchesAsync(new GetBranchesRequest { ObjectIds = objectIds, Grouping = grouping }, token), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            return result.Branches;
        }
        catch (RemoteRpcException exception) when (IsMissing(exception))
        {
            return [..objectIds.Select(static _ => new ObjectBranch { Rows = [] })];
        }
    }

    /// <summary>
    ///     Finds the section whose tree contains an object.
    /// </summary>
    /// <param name="inspectedObject">The object of a command, or the first object of a path.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous search operation.
    ///     The task result contains the section, or the section of this reader if neither tree contains the object.
    /// </returns>
    /// <remarks>The path of an element and of a document states the section without a request.</remarks>
    public async Task<Section> FindSectionAsync(InspectedObject inspectedObject, CancellationToken cancellationToken)
    {
        if (ValuePath.TryParse(inspectedObject.Path, out var path) && path.IsInDocument)
        {
            return Section.Model;
        }

        var branches = await FindBranchesAsync([inspectedObject.ObjectId], default, cancellationToken);

        return branches is [{ Rows.Count: > 0 }] ? Section.Application : section.Section;
    }

    /// <summary>
    ///     Finds the rows that match a text.
    /// </summary>
    /// <param name="text">The text that a person entered.</param>
    /// <param name="skip">The number of rows before the page.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous search operation.
    ///     The task result contains the page of the section.
    /// </returns>
    public async Task<TreeRows> FindAsync(string text, int skip, CancellationToken cancellationToken)
    {
        var page = await FindPageAsync(text, skip, cancellationToken);

        if (section.HasDocuments)
        {
            return page with { Rows = await SelectRowsAsync(page.Rows, cancellationToken) };
        }

        var rows = await SelectRowsAsync(page.Rows, cancellationToken);

        if (rows.Count == 0 && page.TotalCount > PageSize)
        {
            var lastPage = await FindPageAsync(text, page.TotalCount - PageSize, cancellationToken);
            rows = await SelectRowsAsync(lastPage.Rows, cancellationToken);
        }

        return new TreeRows { Rows = rows, Skip = 0, TotalCount = rows.Count };
    }

    /// <summary>
    ///     Reads the descriptions of objects.
    /// </summary>
    /// <param name="objectIds">The identifiers of the objects.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the objects that Revit can read in the order of the identifiers.
    /// </returns>
    public async Task<IReadOnlyList<InspectedObject>> DescribeAsync(IReadOnlyList<string> objectIds, CancellationToken cancellationToken)
    {
        var objects = new List<InspectedObject>(objectIds.Count);

        foreach (var portion in objectIds.Chunk(PageSize))
        {
            objects.AddRange(await DescribePortionAsync(portion, cancellationToken));
        }

        return objects;
    }

    private async Task<IReadOnlyList<InspectedObject>> DescribePortionAsync(IReadOnlyList<string> objectIds, CancellationToken cancellationToken)
    {
        try
        {
            return await requests.SendAsync(token => descriptions.ReadAsync(objectIds, token), cancellationToken);
        }
        catch (RemoteRpcException exception) when (IsMissing(exception) || exception.DeserializedErrorData is CommonErrorData)
        {
            if (objectIds.Count == 1)
            {
                return [];
            }
        }

        var objects = new List<InspectedObject>();

        foreach (var objectId in objectIds)
        {
            objects.AddRange(await DescribePortionAsync([objectId], cancellationToken));
        }

        return objects;
    }

    private Task<TreeRows> FindPageAsync(string text, int skip, CancellationToken cancellationToken)
    {
        return ReadPageAsync(token => tree.FindAsync(new FindRowsRequest { Text = text, Skip = skip, Take = PageSize }, token), cancellationToken);
    }

    private async Task<TreeRows> ReadPageAsync(Func<CancellationToken, Task<TreeRows>> read, CancellationToken cancellationToken)
    {
        var page = await requests.SendAsync(read, cancellationToken);
        openObjects.Add(GetObjectIds(page.Rows));

        if (cancellationToken.IsCancellationRequested)
        {
            openObjects.Release(GetObjectIds(page.Rows));
            cancellationToken.ThrowIfCancellationRequested();
        }

        return page;
    }

    /// <summary>
    ///     Selects the rows of the section, places the document of the window first, and releases the objects of the others. Only the description of an object names the running Revit.
    /// </summary>
    private async Task<IReadOnlyList<TreeRow>> SelectRowsAsync(IReadOnlyList<TreeRow> rows, CancellationToken cancellationToken)
    {
        var branches = rows.Where(row => row is { ObjectId: not null, HasChildren: true }).ToArray();
        IReadOnlyList<TreeRow> selectedRows = [];

        try
        {
            var objects = await DescribeAsync(GetObjectIds(branches), cancellationToken);
            cancellationToken.ThrowIfCancellationRequested();

            var revitIds = objects.Where(inspectedObject => inspectedObject.Path is RevitPath).Select(inspectedObject => inspectedObject.ObjectId).ToHashSet();
            selectedRows = [..rows.Where(row => section.HasDocuments != (row.ObjectId is { } objectId && revitIds.Contains(objectId))).OrderByDescending(row => row.DocumentId is not null && row.DocumentId == document.Id)];

            return selectedRows;
        }
        finally
        {
            openObjects.Release(GetObjectIds(rows.Except(selectedRows)));
        }
    }

    private static IReadOnlyList<string> GetObjectIds(IEnumerable<TreeRow> rows)
    {
        return [..rows.Select(row => row.ObjectId).OfType<string>()];
    }

    private static bool IsMissing(RemoteRpcException exception)
    {
        return exception.DeserializedErrorData is ObjectDeletedError or DocumentClosedError or NotFoundError;
    }
}
