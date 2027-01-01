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
using RevitLookup.Backend.Inspection.Documents;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Backend.Tree;

/// <summary>
///     Finds the places of objects in the tree.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="documents">The documents of Revit.</param>
/// <param name="paths">The paths of the objects.</param>
/// <param name="elements">The elements of the documents.</param>
/// <param name="entryPoints">The objects that the Revit API starts from.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class BranchFinder<TDocument>(IRevitDocuments<TDocument> documents, ObjectPaths<TDocument> paths, IRevitElements<TDocument> elements, IRevitEntryPoints entryPoints) where TDocument : class
{
    /// <summary>
    ///     Finds the row of each object, or the row of the element, the link, or the document that its path starts with.
    /// </summary>
    /// <param name="sources">The objects. The source of a missing object is <see langword="null" />.</param>
    /// <param name="grouping">The grouping of the elements.</param>
    /// <param name="indexes">The indexes of the open documents in the order of their rows.</param>
    /// <param name="batch">The objects of the request.</param>
    /// <returns>The steps of the request. The last step returns the rows from the first level.</returns>
    public IEnumerable<GetBranchesResult?> Find(IEnumerable<InspectedSource<TDocument>?> sources, TreeGrouping grouping, IReadOnlyList<ElementIndex<TDocument>> indexes, ObjectBatch<TDocument> batch)
    {
        var branches = new List<ObjectBranch>();

        foreach (var source in sources)
        {
            var rows = new List<BranchRow>();

            foreach (var _ in source is null ? [] : AddRows(source, grouping, indexes, rows, batch))
            {
                yield return null;
            }

            branches.Add(new ObjectBranch { Rows = rows });
            yield return null;
        }

        yield return new GetBranchesResult { Branches = branches };
    }

    private IEnumerable<object?> AddRows(InspectedSource<TDocument> source, TreeGrouping grouping, IReadOnlyList<ElementIndex<TDocument>> indexes, List<BranchRow> rows, ObjectBatch<TDocument> batch)
    {
        var start = source.Path.Split('.', '[')[0];
        var document = source.Document is null ? null : paths.GetHostDocument(source.Document);
        var isDocument = document is not null && start == paths.GetStart(document);
        var isElement = long.TryParse(start, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var elementId);

        if (!isDocument && !isElement)
        {
            return AddEntryPoints(source.Path, indexes.Count, rows);
        }

        if (indexes.FirstOrDefault(documentIndex => documentIndex.Document.Equals(document)) is not { } index)
        {
            return [];
        }

        var documentRow = new BranchRow { Index = indexes.TakeWhile(neighbor => neighbor != index).Count(), RowId = TreeRowId.Create(TreeRowId.Document, documents.GetDocumentId(index.Document), grouping.ToString()) };

        if (isElement)
        {
            batch.Use(index.Document);

            return AddElement(elementId, grouping, index, documentRow, rows);
        }

        rows.Add(documentRow);

        return [];
    }

    /// <summary>
    ///     Adds the document, the groups, and the row of an element.
    /// </summary>
    /// <remarks>The active view has a row before the groups. The row of an element type can be the group with its elements.</remarks>
    private IEnumerable<object?> AddElement(long elementId, TreeGrouping grouping, ElementIndex<TDocument> index, BranchRow documentRow, List<BranchRow> rows)
    {
        var documentId = documents.GetDocumentId(index.Document);
        var activeViewId = elements.GetActiveView(index.Document) is { } activeView ? elements.GetElementId(activeView) : null;

        if (elementId == activeViewId)
        {
            rows.AddRange([documentRow, new BranchRow { Index = 0, RowId = TreeRowId.Create(TreeRowId.View, documentId, ValueText.Format(elementId)) }]);

            yield break;
        }

        var scope = new GroupScope(grouping);

        foreach (var step in index.Update().Concat(index.Group(scope)))
        {
            yield return step;
        }

        var place = index.Find(elementId, scope);

        if ((place?.Branch ?? index.FindTypeBranch(elementId, scope)) is not { } branch)
        {
            yield break;
        }

        foreach (var step in index.Sort(branch))
        {
            yield return step;
        }

        rows.Add(documentRow);
        AddBranches(branch, activeViewId is null ? 0 : 1, TreeRowId.Create(TreeRowId.Group, documentId, grouping.ToString()), rows);

        if (place is var (entry, _))
        {
            rows.Add(new BranchRow { Index = branch.GetIndex(entry), RowId = TreeRowId.AppendElement(rows[^1].RowId, elementId) });
        }
    }

    /// <summary>
    ///     Adds the groups from the first level to a branch.
    /// </summary>
    private static void AddBranches(ElementBranch branch, int precedingRowCount, string rootId, List<BranchRow> rows)
    {
        if (branch.Parent is not { } parent)
        {
            return;
        }

        var isFirstLevel = parent.Parent is null;
        AddBranches(parent, precedingRowCount, rootId, rows);
        rows.Add(new BranchRow
        {
            Index = parent.GetIndex(branch) + (isFirstLevel ? precedingRowCount : 0),
            RowId = TreeRowId.Append(isFirstLevel ? rootId : rows[^1].RowId, branch.Key)
        });
    }

    /// <summary>
    ///     Adds the running Revit and the entry points that a path starts with.
    /// </summary>
    private IEnumerable<object?> AddEntryPoints(string path, int documentCount, List<BranchRow> rows)
    {
        var parent = entryPoints.Root;
        var nestedRows = new List<BranchRow>();

        while (parent is not null)
        {
            EntryPoint? child = null;

            foreach (var (index, entryPoint) in (parent.GetChildren?.Invoke() ?? []).Index())
            {
                if (entryPoint.Contains(path))
                {
                    child = entryPoint;
                    nestedRows.Add(new BranchRow { Index = index, RowId = TreeRowId.Create(TreeRowId.EntryPoint, entryPoint.Path) });

                    break;
                }
            }

            yield return null;
            parent = child;
        }

        if (nestedRows.Count > 0 || entryPoints.Root.Contains(path))
        {
            rows.AddRange([new BranchRow { Index = documentCount, RowId = TreeRowId.Create(TreeRowId.EntryPoint, entryPoints.Root.Path) }, ..nestedRows]);
        }
    }
}
