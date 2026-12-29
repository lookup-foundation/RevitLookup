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

using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Threading;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Inspection;
using RevitLookup.Contracts.Tree;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Sessions;

namespace RevitLookup.Playground.Revit.Tree;

/// <summary>
///     Reads the tree of the emulated Revit.
/// </summary>
internal sealed class EmulatedTree : ITree
{
    private readonly IRevitEntryPoints _entryPoints;
    private readonly OpenObjects<Document> _objects;
    private readonly RevitQueue _queue;
    private readonly EmulatedRevit _revit;
    private readonly Dictionary<TreeGrouping, ModelTree> _trees = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedTree" /> class.
    /// </summary>
    /// <param name="revit">The Revit with the documents.</param>
    /// <param name="queue">The queue of the requests.</param>
    /// <param name="objects">The open objects.</param>
    /// <param name="entryPoints">The objects that the Revit API starts from.</param>
    public EmulatedTree(EmulatedRevit revit, RevitQueue queue, OpenObjects<Document> objects, IRevitEntryPoints entryPoints)
    {
        _revit = revit;
        _queue = queue;
        _objects = objects;
        _entryPoints = entryPoints;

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
            ? new GetObjectsResult { ObjectIds = [.. branch.GetObjects().Select(Open)], Groups = [..branch.GetGroups()] }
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

    private InspectedSource<Document>? FindObject(string id)
    {
        try
        {
            return _objects.Registry.Resolve(id);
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

    private InspectedSource<Document>? FindByPath(string path)
    {
        try
        {
            return _objects.Find(path, documentId: null).Last();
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
            _trees[grouping] = tree = new ModelTree(_revit.Session, _entryPoints.Root, grouping);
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
            TreeBranch branch => new TreeRow { RowId = branch.Id, Name = branch.Name, Description = branch.Description, ObjectId = branch.Item is { } item ? Open(item) : null, ChildCount = branch.Children.Count },
            SampleElement element => CreateRow(element, parent),
            EntryPoint entryPoint => CreateObjectRow(entryPoint.Name, _objects.Model.GetRowText(_objects.Composer.ReadObject(entryPoint.Value!, document: null).Descriptor), entryPoint),
            InspectedSource<Document> source => CreateFoundRow(_objects.Describe(string.Empty, source), source)
        };

        TreeRow CreateFoundRow(InspectedObject description, InspectedSource<Document> source)
        {
            return CreateObjectRow(description.Name, description.Description, source);
        }

        TreeRow CreateObjectRow(string name, string? description, object item)
        {
            return new TreeRow { RowId = parent.GetRowId(child), Name = name, Description = description, ObjectId = Open(item), ChildCount = 0 };
        }
    }

    /// <summary>
    ///     Creates the row of an element. If the element repeats the name of its branch, the row has the ID as its name and the mark as its text.
    /// </summary>
    private TreeRow CreateRow(SampleElement element, TreeBranch parent)
    {
        var hasRepeatedName = element.Title.Equals(parent.Name, StringComparison.OrdinalIgnoreCase);

        return new TreeRow
        {
            RowId = parent.GetRowId(element),
            Name = hasRepeatedName ? $"{element.Id}" : element.Title,
            Description = hasRepeatedName ? element.Mark : element.Description,
            ObjectId = Open(element),
            ChildCount = 0
        };
    }

    private string Open(object item)
    {
        return _objects.Registry.Add(item switch
        {
            SampleDocument document => _objects.CreateSource(document.Object, document.Object),
            SampleElement element => _objects.CreateSource(element.Object, element.Document.Object),
            EntryPoint entryPoint => new InspectedSource<Document>(entryPoint.Value!, _objects.Model.ActiveDocument, entryPoint.Path),
            _ => (InspectedSource<Document>)item
        });
    }
}
