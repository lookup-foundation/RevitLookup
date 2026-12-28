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
using RevitLookup.Playground.Inspection;
using RevitLookup.Playground.Model;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Sessions;

namespace RevitLookup.Playground.Tree;

/// <summary>
///     Reads the tree of the emulated Revit.
/// </summary>
internal sealed class EmulatedTree : ITree
{
    private static readonly char[] TextSeparators = [',', ';', '\t', '\r', '\n'];

    private readonly OpenObjects _objects;
    private readonly RequestQueue _queue;
    private readonly ObjectReader _reader;
    private readonly EmulatedRevit _revit;
    private readonly Dictionary<TreeGrouping, ModelTree> _trees = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="EmulatedTree" /> class.
    /// </summary>
    /// <param name="revit">The Revit with the document.</param>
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
        return _queue.RunAsync(() =>
        {
            var tree = GetTree(request.Grouping);

            return CreateRows(tree.Roots, tree.Id, skip: 0, tree.Roots.Count);
        }, cancellationToken);
    }

    /// <inheritdoc />
    public Task<TreeRows> GetChildrenAsync(GetChildrenRequest request, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(() =>
        {
            var branch = FindBranch(request.RowId) ?? throw new ContractException(new NotFoundError { MissingPart = request.RowId });

            return CreateRows(branch.Children, branch.Id, request.Skip, request.Take);
        }, cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>The text contains a part of a name, an ID, a unique ID, a path, or several of them after a comma, a semicolon, a tab, or a line break.</remarks>
    public Task<TreeRows> FindAsync(FindRowsRequest request, CancellationToken cancellationToken)
    {
        return _queue.RunAsync(() =>
        {
            var texts = request.Text.Split(TextSeparators, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var matches = FindItems(texts).Select(TreeChild (item) => item).ToArray();

            return CreateRows(matches, "r:found", request.Skip, request.Take);
        }, cancellationToken);
    }

    private IEnumerable<SampleObject> FindItems(string[] texts)
    {
        if (texts.Length == 0 || _revit.Session.Document is not { } document)
        {
            return [];
        }

        var matches = document.Elements.Concat(document.ElementTypes).Where(element => texts.Any(text => IsMatch(element, text))).ToArray();

        return matches.Length == 0 && texts is [var path] && FindByPath(path) is { } item ? [item] : matches;
    }

    private SampleObject? FindByPath(string path)
    {
        try
        {
            return _reader.Open(path).Item;
        }
        catch (ContractException)
        {
            return null;
        }
    }

    private static bool IsMatch(SampleElement element, string text)
    {
        return element.Name.Contains(text, StringComparison.OrdinalIgnoreCase)
               || element.Key == text
               || (text.Length == element.UniqueId.Length && element.UniqueId.Equals(text, StringComparison.OrdinalIgnoreCase));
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
        return Enum.GetValues<TreeGrouping>().Where(grouping => id.StartsWith($"r:{grouping}/", StringComparison.Ordinal)).Select(grouping => GetTree(grouping).FindBranch(id)).FirstOrDefault();
    }

    private TreeRows CreateRows(IReadOnlyList<TreeChild> children, string parentId, int skip, int take)
    {
        return new TreeRows
        {
            Rows = children.Skip(skip).Take(take).Select(child => CreateRow(child, parentId)).ToArray(),
            Skip = skip,
            TotalCount = children.Count
        };
    }

    private TreeRow CreateRow(TreeChild child, string parentId)
    {
        return child switch
        {
            TreeBranch branch => new TreeRow { RowId = branch.Id, Name = branch.Name, ObjectId = branch.Item is { } item ? _objects.Open(item).Id : null, ChildCount = branch.Children.Count },
            SampleObject item => new TreeRow { RowId = $"{parentId}/{item.Key}", Name = item.Name, Description = item.Description, ObjectId = _objects.Open(item).Id, ChildCount = 0 }
        };
    }
}
