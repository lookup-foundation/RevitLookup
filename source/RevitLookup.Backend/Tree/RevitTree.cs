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

using System.Globalization;
using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Backend.Tree;

/// <summary>
///     Represents the tree of the open documents and of the running Revit.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <remarks>Each open document and the running Revit have a row in the first level.</remarks>
internal sealed class RevitTree<TDocument> : ITree, IDisposable where TDocument : class
{
    private readonly BranchFinder<TDocument> _branches;
    private readonly IRevitDocuments<TDocument> _documents;
    private readonly IRevitElements<TDocument> _elements;
    private readonly IRevitEntryPoints _entryPoints;
    private readonly Dictionary<string, ElementIndex<TDocument>> _indexes = [];
    private readonly OpenObjects<TDocument> _objects;
    private readonly RowFactory<TDocument> _rows;
    private readonly TreeSearch<TDocument> _search;

    /// <summary>
    ///     Initializes a new instance of the <see cref="RevitTree{TDocument}" /> class.
    /// </summary>
    /// <param name="objects">The open objects of the client.</param>
    /// <param name="documents">The documents of Revit.</param>
    /// <param name="elements">The elements of the documents.</param>
    /// <param name="entryPoints">The objects that the Revit API starts from.</param>
    /// <param name="rows">The factory of the rows.</param>
    /// <param name="branches">The finder of the rows above an object.</param>
    /// <param name="search">The searches of the client.</param>
    public RevitTree(OpenObjects<TDocument> objects, IRevitDocuments<TDocument> documents, IRevitElements<TDocument> elements, IRevitEntryPoints entryPoints, RowFactory<TDocument> rows, BranchFinder<TDocument> branches, TreeSearch<TDocument> search)
    {
        _objects = objects;
        _documents = documents;
        _elements = elements;
        _entryPoints = entryPoints;
        _rows = rows;
        _branches = branches;
        _search = search;

        _elements.DocumentChanged += OnElementsDocumentChanged;
        _documents.DocumentClosed += OnDocumentsDocumentClosed;
    }

    /// <inheritdoc />
    /// <remarks>An unknown grouping is replaced with the grouping by category.</remarks>
    public Task<TreeRows> GetRootsAsync(GetRootsRequest request, CancellationToken cancellationToken)
    {
        return RunAsync(skip: 0, int.MaxValue, page => AddRoots(ReplaceUnknown(request.Grouping), page), cancellationToken);
    }

    /// <inheritdoc />
    public Task<TreeRows> GetChildrenAsync(GetChildrenRequest request, CancellationToken cancellationToken)
    {
        return RunAsync(request.Skip, request.Take, page => AddChildren(request.RowId, page), cancellationToken);
    }

    /// <inheritdoc />
    public Task<GetObjectsResult> GetObjectsAsync(GetObjectsRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync(batch => GetObjects(request.RowId, batch), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>An unknown grouping is replaced with the grouping by category.</remarks>
    public Task<GetBranchesResult> GetBranchesAsync(GetBranchesRequest request, CancellationToken cancellationToken)
    {
        return _objects.RunAsync(_ => _branches.Find(request.ObjectIds.Select(FindSource), ReplaceUnknown(request.Grouping), GetIndexes()), cancellationToken);
    }

    /// <inheritdoc />
    /// <remarks>If several documents are open, the result contains one row for each document with a match.</remarks>
    public Task<TreeRows> FindAsync(FindRowsRequest request, CancellationToken cancellationToken)
    {
        return RunAsync(request.Skip, request.Take, page => _search.AddRows(request.Text, GetIndexes(), page), cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _elements.DocumentChanged -= OnElementsDocumentChanged;
        _documents.DocumentClosed -= OnDocumentsDocumentClosed;
    }

    private void OnElementsDocumentChanged(object? sender, DocumentChange<TDocument> change)
    {
        _search.Invalidate();

        foreach (var index in _indexes.Values)
        {
            if (index.Document.Equals(change.Document))
            {
                index.Invalidate(change.ElementIds);
            }
        }
    }

    private void OnDocumentsDocumentClosed(object? sender, EventArgs eventArgs)
    {
        _search.Invalidate();
        var closedDocuments = _indexes.Where(entry => !_documents.IsOpen(entry.Value.Document)).Select(static entry => entry.Key).ToList();

        foreach (var documentId in closedDocuments)
        {
            _indexes.Remove(documentId);
        }
    }

    /// <summary>
    ///     Finds an open object.
    /// </summary>
    /// <returns>The object, or <see langword="null" /> if it is deleted or its document is closed.</returns>
    private InspectedSource<TDocument>? FindSource(string objectId)
    {
        try
        {
            return _objects.Registry.Resolve(objectId);
        }
        catch (ContractException exception) when (exception.Error is ObjectDeletedError or DocumentClosedError)
        {
            return null;
        }
    }

    private Task<TreeRows> RunAsync(int skip, int take, Func<RowPage<TDocument>, IEnumerable<object?>> addRows, CancellationToken cancellationToken)
    {
        return _objects.RunAsync(GetSteps, cancellationToken);

        IEnumerable<TreeRows?> GetSteps(ObjectBatch<TDocument> batch)
        {
            var page = new RowPage<TDocument>(skip, take, batch);

            foreach (var _ in addRows.Invoke(page))
            {
                yield return null;
            }

            yield return page.ToRows();
        }
    }

    private IEnumerable<object?> AddRoots(TreeGrouping grouping, RowPage<TDocument> page)
    {
        foreach (var document in page.Select(_documents.OpenDocuments))
        {
            page.Add(_rows.CreateDocument(document, TreeRowId.Create(TreeRowId.Document, _documents.GetDocumentId(document), grouping.ToString()), childCount: null, page.Batch));
            yield return null;
        }

        foreach (var root in page.Select([_entryPoints.Root]))
        {
            page.Add(_rows.CreateRoot(root, TreeRowId.Create(TreeRowId.EntryPoint, root.Path), root.GetChildren!.Invoke().Count, page.Batch));
        }
    }

    private IEnumerable<object?> AddChildren(string rowId, RowPage<TDocument> page)
    {
        var names = TreeRowId.Parse(rowId);

        return names switch
        {
            [TreeRowId.Document, var documentId, var name] when TryParseGrouping(name, out var grouping) => AddDocument(FindDocument(documentId), grouping, page),
            [TreeRowId.Group, var documentId, var name, ..] when TryParseGrouping(name, out var grouping) => AddGroup(rowId, FindDocument(documentId), new GroupScope(grouping), names.Skip(3), page),
            [TreeRowId.View, var documentId, var id, ..] when TryParseId(id, out var viewId) => AddGroup(rowId, FindDocument(documentId), new GroupScope(TreeGrouping.Category, viewId), names.Skip(3), page),
            [TreeRowId.EntryPoint, var path] => AddEntryPoint(rowId, path, page),
            [TreeRowId.Search, var number, ..] => _search.AddChildren(number, [..names.Skip(2)], GetIndexes(), page) ?? throw TreeRowId.CreateMissingException(rowId),
            _ => throw TreeRowId.CreateMissingException(rowId)
        };
    }

    /// <summary>
    ///     Adds the active view and the groups of a document.
    /// </summary>
    private IEnumerable<object?> AddDocument(TDocument document, TreeGrouping grouping, RowPage<TDocument> page)
    {
        if (_elements.GetActiveView(document) is { } activeView && _elements.GetElementId(activeView) is { } viewId)
        {
            foreach (var view in page.Select([activeView]))
            {
                page.Add(_rows.CreateActiveView(view, viewId, document, page.Batch));
            }
        }

        yield return null;

        foreach (var step in AddGroup(TreeRowId.Create(TreeRowId.Group, _documents.GetDocumentId(document), grouping.ToString()), document, new GroupScope(grouping), keys: [], page))
        {
            yield return step;
        }
    }

    /// <summary>
    ///     Adds the children of the group that the keys select.
    /// </summary>
    private IEnumerable<object?> AddGroup(string rowId, TDocument document, GroupScope scope, IEnumerable<string> keys, RowPage<TDocument> page)
    {
        return _documents.WhileOpen(document, AddRows());

        IEnumerable<object?> AddRows()
        {
            var index = GetIndex(document);

            foreach (var step in GroupElements(index, scope))
            {
                yield return step;
            }

            var branch = index.GetGroups(scope).Find(keys) ?? throw TreeRowId.CreateMissingException(rowId);

            foreach (var child in page.Select(branch.Branches))
            {
                page.Add(RowFactory<TDocument>.CreateBranch(child, rowId));
                yield return null;
            }

            foreach (var step in index.Sort(branch))
            {
                yield return step;
            }

            foreach (var entry in page.Select(branch.Elements))
            {
                if (_rows.CreateElement(entry, index, rowId, branch.Name, page.Batch) is { } row)
                {
                    page.Add(row);
                }

                yield return null;
            }
        }
    }

    /// <summary>
    ///     Reads the changed elements and groups all elements of the document.
    /// </summary>
    private static IEnumerable<object?> GroupElements(ElementIndex<TDocument> index, GroupScope scope)
    {
        return index.Update().Concat(index.Group(scope));
    }

    private IEnumerable<GetObjectsResult?> GetObjects(string rowId, ObjectBatch<TDocument> batch)
    {
        var names = TreeRowId.Parse(rowId);

        return names switch
        {
            [TreeRowId.Group, var documentId, var name, _, ..] when TryParseGrouping(name, out var grouping) => GetGroupObjects(rowId, FindDocument(documentId), new GroupScope(grouping), names.Skip(3), batch),
            [TreeRowId.View, var documentId, var id, _, ..] when TryParseId(id, out var viewId) => GetGroupObjects(rowId, FindDocument(documentId), new GroupScope(TreeGrouping.Category, viewId), names.Skip(3), batch),
            [TreeRowId.EntryPoint, var path] when _entryPoints.Root.Find(path) is { Value: null } => GetRowObjects(rowId, batch),
            [TreeRowId.Search, _, _, _] => GetRowObjects(rowId, batch),
            _ => throw TreeRowId.CreateMissingException(rowId)
        };
    }

    /// <summary>
    ///     Reads the elements of the group that the keys select.
    /// </summary>
    private IEnumerable<GetObjectsResult?> GetGroupObjects(string rowId, TDocument document, GroupScope scope, IEnumerable<string> keys, ObjectBatch<TDocument> batch)
    {
        return _documents.WhileOpen(document, Read());

        IEnumerable<GetObjectsResult?> Read()
        {
            var index = GetIndex(document);

            foreach (var _ in GroupElements(index, scope))
            {
                yield return null;
            }

            var branch = index.GetGroups(scope).Find(keys) ?? throw TreeRowId.CreateMissingException(rowId);
            var objectIds = new List<string>(branch.ElementCount);
            var groups = new List<ObjectGroup>(branch.Branches.Count);

            foreach (var child in branch.Branches)
            {
                var groupStart = objectIds.Count;

                foreach (var _ in AddObjects(child))
                {
                    yield return null;
                }

                groups.Add(new ObjectGroup { RowId = TreeRowId.Append(rowId, child.Key), Name = child.Name, ObjectCount = objectIds.Count - groupStart });
            }

            foreach (var _ in AddElements(branch))
            {
                yield return null;
            }

            yield return new GetObjectsResult { ObjectIds = objectIds, Groups = groups };
            yield break;

            IEnumerable<object?> AddObjects(ElementBranch parent)
            {
                return parent.Branches.SelectMany(AddObjects).Concat(AddElements(parent));
            }

            IEnumerable<object?> AddElements(ElementBranch parent)
            {
                foreach (var step in index.Sort(parent))
                {
                    yield return step;
                }

                foreach (var entry in parent.Elements)
                {
                    if (_elements.FindElement(document, entry.Properties.ElementId) is { } element)
                    {
                        objectIds.Add(batch.Add(_objects.CreateSource(element, document)));
                    }

                    yield return null;
                }
            }
        }
    }

    /// <summary>
    ///     Reads the objects of the rows directly below a branch.
    /// </summary>
    private IEnumerable<GetObjectsResult?> GetRowObjects(string rowId, ObjectBatch<TDocument> batch)
    {
        var page = new RowPage<TDocument>(skip: 0, int.MaxValue, batch);

        foreach (var _ in AddChildren(rowId, page))
        {
            yield return null;
        }

        yield return new GetObjectsResult { ObjectIds = [..page.ToRows().Rows.Select(static row => row.ObjectId).OfType<string>()], Groups = [] };
    }

    private IEnumerable<object?> AddEntryPoint(string rowId, string path, RowPage<TDocument> page)
    {
        var parent = _entryPoints.Root.Find(path) ?? throw TreeRowId.CreateMissingException(rowId);
        yield return null;

        var level = parent.GetChildren?.Invoke() ?? [];

        foreach (var entryPoint in page.Select(level))
        {
            page.Add(_rows.CreateEntryPoint(entryPoint, level, page.Batch));
            yield return null;
        }
    }

    private TDocument FindDocument(string documentId)
    {
        return _documents.FindDocument(documentId) ?? throw new ContractException(new DocumentClosedError());
    }

    private IReadOnlyList<ElementIndex<TDocument>> GetIndexes()
    {
        return [.._documents.OpenDocuments.Select(GetIndex)];
    }

    private ElementIndex<TDocument> GetIndex(TDocument document)
    {
        var documentId = _documents.GetDocumentId(document);

        if (!_indexes.TryGetValue(documentId, out var index))
        {
            _indexes[documentId] = index = new ElementIndex<TDocument>(document, _elements);
        }

        return index;
    }

    private static TreeGrouping ReplaceUnknown(TreeGrouping grouping)
    {
        return grouping is TreeGrouping.UnknownFutureValue ? TreeGrouping.Category : grouping;
    }

    private static bool TryParseGrouping(string name, out TreeGrouping grouping)
    {
        return Enum.TryParse(name, out grouping);
    }

    private static bool TryParseId(string text, out long elementId)
    {
        return long.TryParse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out elementId);
    }
}
