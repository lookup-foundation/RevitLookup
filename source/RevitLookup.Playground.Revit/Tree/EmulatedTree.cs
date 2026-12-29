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

using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Tree;
using RevitLookup.Playground.Revit.Inspection;
using RevitLookup.Playground.Revit.Model;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Tree;

/// <summary>
///     Reads the tree of the emulated Revit.
/// </summary>
internal sealed class EmulatedTree : ITree
{
    private readonly OpenObjects _objects;
    private readonly RequestQueue _queue;
    private readonly ObjectReader _reader;
    private readonly EmulatedRevit _revit;
    private readonly Dictionary<TreeGrouping, ModelTree> _trees = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedTree" /> class.
    /// </summary>
    /// <param name="revit">The Revit with the documents.</param>
    /// <param name="queue">The queue of the requests.</param>
    /// <param name="objects">The open objects.</param>
    /// <param name="reader">The reader of the objects.</param>
    public EmulatedTree(EmulatedRevit revit, RequestQueue queue, OpenObjects objects, ObjectReader reader)
    {
        _revit = revit;
        _queue = queue;
        _objects = objects;
        _reader = reader;

        revit.StateChanged += (_, _) => _trees.Clear();
        revit.TransactionCommitted += (_, _) => _trees.Clear();
    }

    /// <inheritdoc />
    public Task<TreeRows> GetRootsAsync(GetRootsRequest request, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(() => CreateRows(GetTree(request.Grouping).Root, skip: 0, int.MaxValue), cancellationToken);
    }

    /// <inheritdoc />
    public Task<TreeRows> GetChildrenAsync(GetChildrenRequest request, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(() =>
        {
            var branch = FindBranch(request.RowId) ?? throw new ContractException(new NotFoundError { MissingPart = request.RowId });

            return CreateRows(branch, request.Skip, request.Take);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<GetObjectsResult> GetObjectsAsync(GetObjectsRequest request, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(() => FindBranch(request.RowId) is { Item: null } branch
            ? new GetObjectsResult { ObjectIds = [..branch.GetObjects().Select(item => _objects.Open(item).Id)], Groups = [..branch.GetGroups()] }
            : throw new ContractException(new NotFoundError { MissingPart = request.RowId }), cancellationToken);
    }

    /// <inheritdoc />
    public Task<GetBranchesResult> GetBranchesAsync(GetBranchesRequest request, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(() => new GetBranchesResult { Branches = GetTree(request.Grouping).FindBranches([..request.ObjectIds.Select(FindObject)]) }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<TreeRows> FindAsync(FindRowsRequest request, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(() => CreateRows(Find(request.Text).Root, request.Skip, request.Take), cancellationToken);
    }

    private OpenObject? FindObject(string id)
    {
        try
        {
            return _objects.Get(id);
        }
        catch (ContractException exception) when (exception.Error is ObjectDeletedError or DocumentClosedError)
        {
            return null;
        }
    }

    private FoundTree Find(string text)
    {
        return new FoundTree(text, GetTree(TreeGrouping.Category), FindByPath);
    }

    private SampleObject? FindByPath(string path)
    {
        try
        {
            return _reader.Open(path, _revit.Session.Document).Item;
        }
        catch (ContractException)
        {
            return null;
        }
    }

    private ModelTree GetTree(TreeGrouping grouping)
    {
        if (!_trees.TryGetValue(grouping, out var tree))
        {
            _trees[grouping] = tree = new ModelTree(_revit.Session, grouping);
        }

        return tree;
    }

    private TreeBranch? FindBranch(string id)
    {
        if (FoundTree.FindText(id) is { } text)
        {
            return Find(text).FindBranch(id);
        }

        return Enum.GetValues<TreeGrouping>()
            .Where(grouping => id.StartsWith($"r:{grouping}/", StringComparison.Ordinal))
            .Select(grouping => GetTree(grouping).FindBranch(id))
            .FirstOrDefault();
    }

    private TreeRows CreateRows(TreeBranch parent, int skip, int take)
    {
        return new TreeRows
        {
            Rows = [..parent.Children.Skip(skip).Take(take).Select(child => CreateRow(child, parent))],
            Skip = skip,
            TotalCount = parent.Children.Count
        };
    }

    private TreeRow CreateRow(TreeChild child, TreeBranch parent)
    {
        return child switch
        {
            TreeBranch branch => new TreeRow { RowId = branch.Id, Name = branch.Name, Description = branch.Description, ObjectId = branch.Item is { } item ? _objects.Open(item).Id : null, ChildCount = branch.Children.Count },
            SampleObject item => CreateRow(item, parent)
        };
    }

    /// <summary>
    ///     Creates the row of an object. If an element repeats the name of its branch, the row has the ID as its name and the mark as its text.
    /// </summary>
    private TreeRow CreateRow(SampleObject item, TreeBranch parent)
    {
        var element = item as SampleElement;
        var hasRepeatedName = element is not null && item.Title.Equals(parent.Name, StringComparison.OrdinalIgnoreCase);

        // Only the path in the search finds an object without a key
        var openObject = item.Key is null ? _reader.Open(FoundTree.FindText(parent.Id)!, _revit.Session.Document) : _objects.Open(item);

        return new TreeRow
        {
            RowId = parent.GetRowId(item),
            Name = hasRepeatedName ? element!.Key : item.Title,
            Description = hasRepeatedName ? element!.Mark : item.Description,
            ObjectId = openObject.Id,
            ChildCount = 0
        };
    }
}
