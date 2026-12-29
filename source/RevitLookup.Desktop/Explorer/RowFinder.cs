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

using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Desktop.Sessions;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Finds the rows of the open objects.
/// </summary>
/// <param name="tree">The rows that the window has.</param>
/// <param name="reader">The requests of the rows and of the objects.</param>
/// <param name="session">The session with the documents of the tree.</param>
internal sealed class RowFinder(ExplorerTree tree, ExplorerReader reader, RevitSession session)
{
    /// <summary>
    ///     The number of the pages that the window requests for the rows of several objects.
    /// </summary>
    /// <remarks>Each page is a separate request to Revit.</remarks>
    public const int PageLimit = 100;

    /// <summary>
    ///     The number of the objects whose rows fit into <see cref="PageLimit" /> pages.
    /// </summary>
    public const int ObjectLimit = PageLimit * ExplorerReader.PageSize;

    /// <summary>
    ///     The rows of the objects on the open path. The tree can have no such row.
    /// </summary>
    private readonly Dictionary<string, string> _rowIds = [];

    /// <summary>
    ///     A value indicating whether the rows of the open objects require more than <see cref="PageLimit" /> pages.
    /// </summary>
    private bool _isLimited;

    /// <summary>
    ///     Gets or sets the last branch whose objects the tree opened, or <see langword="null" />.
    /// </summary>
    public ExplorerBranch? Branch { get; set; }

    /// <summary>
    ///     Finds the rows of the last step on a path that has a row.
    /// </summary>
    /// <param name="path">The identifiers of the objects on each step.</param>
    /// <param name="describe">A function that returns the objects of the last step.</param>
    /// <param name="grouping">The grouping of the tree, or <see langword="null" /> for the result of a search, which contains only the loaded rows.</param>
    /// <param name="pages">The instance that receives the missing pages of the tree.</param>
    /// <param name="cancellationToken">A <see cref="CancellationToken" /> used to cancel the operation.</param>
    /// <returns>
    ///     A task that represents the asynchronous search operation.
    ///     The task result contains the rows. If the rows of several objects require more than <see cref="PageLimit" /> pages, the rows after the first one are among the loaded rows.
    /// </returns>
    public async Task<FoundRows> FindAsync(IReadOnlyList<IReadOnlyList<string>> path, Func<Task<IReadOnlyList<InspectedObject>>> describe, TreeGrouping? grouping, PendingPages pages, CancellationToken cancellationToken)
    {
        foreach (var closedId in _rowIds.Keys.Except(path.SelectMany(step => step)).ToArray())
        {
            _rowIds.Remove(closedId);
        }

        for (var index = path.Count - 1; index >= 0; index--)
        {
            var objectIds = path[index];
            var foundRows = new FoundRows { ObjectIds = objectIds, Rows = [], Pages = pages, Grouping = grouping };

            if (Branch is { } branch && branch.ObjectIds == objectIds)
            {
                foundRows = await FindBranchAsync(foundRows, branch, cancellationToken);

                // The tree marks the rows of a large set only through its branch
                if (foundRows.Rows.Count > 0 || objectIds.Count > ObjectLimit)
                {
                    return foundRows;
                }
            }

            if (objectIds.All(_rowIds.ContainsKey) && SelectLoadedRows(foundRows, tree.LoadedRows.Select(row => row.Content!)) is { Rows.Count: > 0 } loadedRows && (_isLimited || !loadedRows.HasMissingRows))
            {
                return loadedRows;
            }

            var describeStep = index == path.Count - 1 ? describe : () => reader.DescribeAsync(objectIds, cancellationToken);
            foundRows = grouping switch
            {
                { } treeGrouping when objectIds.Count == 1 => await FindRowAsync(foundRows, describeStep, treeGrouping, cancellationToken),
                { } treeGrouping when objectIds.Count <= ObjectLimit => await FindRowsAsync(foundRows, treeGrouping, cancellationToken),
                _ => await FindLoadedRowsAsync(foundRows, describeStep, cancellationToken)
            };

            if (foundRows.Rows.Count > 0)
            {
                return foundRows;
            }
        }

        return new FoundRows { ObjectIds = [], Rows = [], HasMissingRows = grouping is null || path.Any(step => step.Count > ObjectLimit), Pages = pages, Grouping = grouping };
    }

    /// <summary>
    ///     Records the row of an open object.
    /// </summary>
    /// <param name="objectId">The identifier of the object.</param>
    /// <param name="rowId">The identifier of the row.</param>
    public void Remember(string objectId, string rowId)
    {
        _rowIds[objectId] = rowId;
    }

    /// <summary>
    ///     Removes the recorded rows.
    /// </summary>
    public void Forget()
    {
        _isLimited = false;
        _rowIds.Clear();
    }

    /// <summary>
    ///     Adds the descriptions of the open objects to their rows.
    /// </summary>
    /// <param name="objects">The open objects.</param>
    /// <remarks>The method ignores an object whose row can contain the owner or a group.</remarks>
    public void Describe(IReadOnlyList<InspectedObject> objects)
    {
        var elements = objects
            .Where(openObject => IsElementOfTree(openObject) && _rowIds.ContainsKey(openObject.ObjectId))
            .DistinctBy(openObject => _rowIds[openObject.ObjectId])
            .ToDictionary(openObject => _rowIds[openObject.ObjectId]);

        foreach (var row in tree.FindRows(elements.Keys))
        {
            if (row.Content is { ObjectId: { } rowObjectId, RowId: var rowId })
            {
                row.Object = elements[rowId] with { ObjectId = rowObjectId };
            }
        }
    }

    private async Task<FoundRows> FindBranchAsync(FoundRows foundRows, ExplorerBranch branch, CancellationToken cancellationToken)
    {
        // Revit returns the rows above an object, and the branch is one of them
        if (foundRows.Grouping is { } grouping && !GetLoadedIds().Contains(branch.RowIds[0]) && branch.ObjectIds is [var objectId, ..])
        {
            await ReadBranchesAsync(foundRows with { ObjectIds = [objectId] }, grouping, cancellationToken);
        }

        var loadedIds = GetLoadedIds();
        FoundRow[] rows = [..branch.RowIds.Where(loadedIds.Contains).Select(rowId => new FoundRow(rowId, Object: null))];

        return foundRows with { Rows = rows, HasMissingRows = rows.Length < branch.RowIds.Count };

        HashSet<string> GetLoadedIds()
        {
            return [..foundRows.Pages.Rows.Concat(tree.LoadedRows.Select(row => row.Content!)).Select(row => row.RowId)];
        }
    }

    /// <summary>
    ///     Finds the row of an object or of its owner.
    /// </summary>
    /// <remarks>The group with the elements of an open type has no object.</remarks>
    private async Task<FoundRows> FindRowAsync(FoundRows foundRows, Func<Task<IReadOnlyList<InspectedObject>>> describe, TreeGrouping grouping, CancellationToken cancellationToken)
    {
        if (await ReadBranchesAsync(foundRows, grouping, cancellationToken) is not [var row] || await describe.Invoke() is not [var openObject])
        {
            return foundRows;
        }

        var rowObject = row.ObjectId is { } rowObjectId ? await DescribeRowAsync(rowObjectId, openObject, cancellationToken) : null;

        return foundRows with { Rows = [new FoundRow(row.RowId, rowObject)], Owner = rowObject?.Identity.Equals(openObject.Identity) is true ? null : rowObject };
    }

    /// <summary>
    ///     Finds the rows of several objects or of their owners. The rows appear before Revit describes all objects.
    /// </summary>
    private async Task<FoundRows> FindRowsAsync(FoundRows foundRows, TreeGrouping grouping, CancellationToken cancellationToken)
    {
        return SelectLoadedRows(foundRows, await ReadBranchesAsync(foundRows, grouping, cancellationToken));
    }

    /// <summary>
    ///     Selects the recorded rows of the objects.
    /// </summary>
    private FoundRows SelectLoadedRows(FoundRows foundRows, IEnumerable<TreeRow> loadedRows)
    {
        var loadedIds = loadedRows.Select(row => row.RowId).ToHashSet();
        string[] rowIds = [..foundRows.ObjectIds.Select(objectId => _rowIds.GetValueOrDefault(objectId)).OfType<string>().Distinct()];
        FoundRow[] rows = [..rowIds.Where(loadedIds.Contains).Select(rowId => new FoundRow(rowId, Object: null))];

        return foundRows with { Rows = rows, HasMissingRows = rows.Length < rowIds.Length };
    }

    /// <summary>
    ///     Records the rows of objects or of their owners and reads the missing pages with these rows.
    /// </summary>
    /// <returns>
    ///     A task that represents the asynchronous read operation.
    ///     The task result contains the loaded rows among the recorded ones.
    /// </returns>
    private async Task<IReadOnlyList<TreeRow>> ReadBranchesAsync(FoundRows foundRows, TreeGrouping grouping, CancellationToken cancellationToken)
    {
        var pages = foundRows.Pages;
        var branches = await reader.FindBranchesAsync(foundRows.ObjectIds, grouping, cancellationToken);
        var rootIds = (pages.Roots ?? tree.Root.Children.Select(root => root.Content).OfType<TreeRow>()).Select(root => root.RowId).ToHashSet();
        var visibleBranches = foundRows.ObjectIds.Zip(branches, (objectId, branch) => (ObjectId: objectId, branch.Rows)).Where(branch => branch.Rows is [var root, ..] && rootIds.Contains(root.RowId)).ToArray();

        foreach (var (objectId, rows) in visibleBranches)
        {
            Remember(objectId, rows[^1].RowId);
        }

        var loadedIds = tree.LoadedRows.Select(row => row.Content!.RowId).ToHashSet();
        var missingPages = visibleBranches.SelectMany(branch => FindMissingPages(branch.Rows, loadedIds)).Distinct().ToArray();
        _isLimited = missingPages.Length > PageLimit;

        if (_isLimited)
        {
            missingPages = [..FindMissingPages(visibleBranches[0].Rows, loadedIds)];
        }

        await Task.WhenAll(missingPages.Select(page => pages.ReadAsync(page.ParentId, page.Skip, cancellationToken)));
        var rowIds = visibleBranches.Select(branch => branch.Rows[^1].RowId).ToHashSet();

        return [..pages.Rows.Concat(tree.LoadedRows.Select(row => row.Content!)).Where(row => rowIds.Remove(row.RowId))];
    }

    private static IEnumerable<(string ParentId, int Skip)> FindMissingPages(IReadOnlyList<BranchRow> branch, HashSet<string> loadedIds)
    {
        return branch.Zip(branch.Skip(1))
            .SkipWhile(pair => loadedIds.Contains(pair.Second.RowId))
            .Select(pair => (pair.First.RowId, ExplorerReader.GetPageStart(pair.Second.Index)));
    }

    /// <summary>
    ///     Describes the object of a row. The row of an element contains the element itself, and the row of another object can contain its owner or the link of its document.
    /// </summary>
    private async Task<InspectedObject> DescribeRowAsync(string rowObjectId, InspectedObject openObject, CancellationToken cancellationToken)
    {
        if (!IsElementOfTree(openObject) && await reader.DescribeAsync([rowObjectId], cancellationToken) is [var rowObject])
        {
            return rowObject;
        }

        return openObject with { ObjectId = rowObjectId };
    }

    /// <summary>
    ///     Determines whether an object is an element of a document in the tree.
    /// </summary>
    /// <remarks>The tree has no row for an element of a linked document.</remarks>
    private bool IsElementOfTree(InspectedObject openObject)
    {
        return openObject.Element is { } element && session.State.Documents.Any(document => document.Id == element.DocumentId);
    }

    /// <summary>
    ///     Finds the rows of objects among the rows that the window has. In a tree with a grouping, reads the branch of the first object.
    /// </summary>
    /// <remarks>
    ///     A row names only the identifier of its object, and each response contains another one.
    ///     The method requests the descriptions of the rows and compares the objects.
    /// </remarks>
    private async Task<FoundRows> FindLoadedRowsAsync(FoundRows foundRows, Func<Task<IReadOnlyList<InspectedObject>>> describe, CancellationToken cancellationToken)
    {
        if (foundRows.Grouping is { } grouping)
        {
            await ReadBranchesAsync(foundRows with { ObjectIds = [foundRows.ObjectIds[0]] }, grouping, cancellationToken);
        }

        var missingObjects = (await describe.Invoke()).DistinctBy(openObject => openObject.Identity).ToDictionary(openObject => openObject.Identity);
        var treeRows = tree.LoadedRows.Where(row => row.Content!.ObjectId is not null).ToArray();
        var pageRows = foundRows.Pages.Rows.Where(row => row.ObjectId is not null).ToArray();

        string[] unknownIds = [..treeRows.Where(row => row.Object is null).Select(row => row.Content!.ObjectId!), ..pageRows.Select(row => row.ObjectId!)];
        var descriptions = (await reader.DescribeAsync(unknownIds, cancellationToken)).DistinctBy(rowObject => rowObject.ObjectId).ToDictionary(rowObject => rowObject.ObjectId);
        var rowsByObject = new Dictionary<string, FoundRow>();

        foreach (var row in treeRows)
        {
            row.Object ??= descriptions.GetValueOrDefault(row.Content!.ObjectId!);
            Compare(row.Content!, row.Object);
        }

        foreach (var row in pageRows)
        {
            Compare(row, descriptions.GetValueOrDefault(row.ObjectId!));
        }

        return foundRows with { Rows = [..foundRows.ObjectIds.Select(objectId => rowsByObject.GetValueOrDefault(objectId)).OfType<FoundRow>()], HasMissingRows = true };

        void Compare(TreeRow row, InspectedObject? rowObject)
        {
            if (rowObject is not null && missingObjects.Remove(rowObject.Identity, out var openObject))
            {
                Remember(openObject.ObjectId, row.RowId);
                rowsByObject[openObject.ObjectId] = new FoundRow(row.RowId, openObject with { ObjectId = row.ObjectId! });
            }
        }
    }
}
