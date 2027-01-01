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
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Values;
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Backend.Tree.Search;

/// <summary>
///     Represents the searches of one client and the rows of their results.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="finder">The finder of the matches.</param>
/// <param name="rows">The factory of the rows.</param>
/// <param name="documents">The documents of Revit.</param>
/// <param name="entryPoints">The objects that the Revit API starts from.</param>
/// <remarks>
///     <para>The parts of the last result don't repeat the search. The identifier of a row repeats the search of its text.</para>
///     <para>Only the Revit thread calls the methods.</para>
/// </remarks>
internal sealed class TreeSearch<TDocument>(TreeFinder<TDocument> finder, TreeRowFactory<TDocument> rows, IRevitDocuments<TDocument> documents, IRevitEntryPoints entryPoints) where TDocument : class
{
    private const string ElementTypesPart = "types";
    private const string RevitPart = "revit";
    private const string ValuePart = "value";

    private readonly List<string> _texts = [];

    private int _changeCount;
    private SearchResult<TDocument>? _lastResult;

    /// <summary>
    ///     Removes the last result after a change of a document.
    /// </summary>
    public void Invalidate()
    {
        _lastResult = null;
        _changeCount++;
    }

    /// <summary>
    ///     Adds the rows that match a text.
    /// </summary>
    /// <param name="text">The text that a person entered.</param>
    /// <param name="indexes">The indexes of the open documents.</param>
    /// <param name="page">The requested part of the rows.</param>
    /// <returns>The steps of the request.</returns>
    public IEnumerable<object?> AddRows(string text, IReadOnlyList<ElementIndex<TDocument>> indexes, RowPage<TDocument> page)
    {
        var number = _texts.IndexOf(text);

        if (number < 0)
        {
            number = _texts.Count;
            _texts.Add(text);
        }

        return AddRows(number, parts: [], indexes, page);
    }

    /// <summary>
    ///     Adds the children of a row of a result.
    /// </summary>
    /// <param name="number">The number of the search from the identifier of the row.</param>
    /// <param name="parts">The names of the part of the result from the identifier of the row.</param>
    /// <param name="indexes">The indexes of the open documents.</param>
    /// <param name="page">The requested part of the rows.</param>
    /// <returns>The steps of the request, or <see langword="null" /> if the client started no search with the number.</returns>
    public IEnumerable<object?>? AddChildren(string number, string[] parts, IReadOnlyList<ElementIndex<TDocument>> indexes, RowPage<TDocument> page)
    {
        return int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var index) && index < _texts.Count ? AddRows(index, parts, indexes, page) : null;
    }

    private IEnumerable<object?> AddRows(int number, string[] parts, IReadOnlyList<ElementIndex<TDocument>> indexes, RowPage<TDocument> page)
    {
        foreach (var index in indexes)
        {
            page.Batch.Use(index.Document);
        }

        var result = _lastResult;
        var isLastResult = result is not null && result.Text == _texts[number] && result.Documents.Select(static matches => matches.Index).SequenceEqual(indexes);

        if (!isLastResult)
        {
            var changeCount = _changeCount;
            foreach (var foundResult in finder.Find(_texts[number], indexes, page.Batch))
            {
                yield return null;
                result = foundResult;
            }

            _lastResult = changeCount == _changeCount ? result : null;
        }

        foreach (var step in AddRows(TreeRowId.Create([TreeRowId.Search, ValueText.Format(number), ..parts]), result!, parts, page))
        {
            yield return step;
        }
    }

    private IEnumerable<object?> AddRows(string rowId, SearchResult<TDocument> result, string[] parts, RowPage<TDocument> page)
    {
        if (parts is [])
        {
            return AddResult(rowId, result, page);
        }

        if (parts is [RevitPart])
        {
            return AddEntryPoints(result.EntryPoints, page);
        }

        var matches = result.Documents.FirstOrDefault(matches => GetDocumentId(matches) == parts[0]) ?? throw TreeRowId.CreateMissingException(rowId);

        return parts switch
        {
            [_] => AddMatches(rowId, matches, page),
            [_, ElementTypesPart] => AddElements(rowId, matches.Index, matches.ElementTypes, page),
            _ => throw TreeRowId.CreateMissingException(rowId)
        };
    }

    private IEnumerable<object?> AddResult(string rowId, SearchResult<TDocument> result, RowPage<TDocument> page)
    {
        if (result.Documents is [var singleDocument])
        {
            foreach (var step in AddMatches(TreeRowId.Append(rowId, GetDocumentId(singleDocument)), singleDocument, page))
            {
                yield return step;
            }
        }
        else
        {
            foreach (var matches in page.Select([..result.Documents.Where(static matches => !matches.IsEmpty)]))
            {
                page.Add(rows.CreateDocument(matches.Index.Document, TreeRowId.Append(rowId, GetDocumentId(matches)), matches.RowCount, page.Batch));
                yield return null;
            }
        }

        IReadOnlyList<EntryPoint> roots = result.EntryPoints.Count > 0 ? [entryPoints.Root] : [];

        foreach (var root in page.Select(roots))
        {
            page.Add(rows.CreateRoot(root, TreeRowId.Append(rowId, RevitPart), result.EntryPoints.Count, page.Batch));
        }

        IReadOnlyList<InspectedSource<TDocument>> values = result.Value is null ? [] : [result.Value];

        foreach (var value in page.Select(values))
        {
            page.Add(rows.CreateValue(value, TreeRowId.Append(rowId, ValuePart), page.Batch));
        }
    }

    private IEnumerable<object?> AddMatches(string rowId, DocumentMatches<TDocument> matches, RowPage<TDocument> page)
    {
        var groupsId = TreeRowId.Create(TreeRowId.Group, GetDocumentId(matches), nameof(TreeGrouping.Category));

        foreach (var category in page.Select(matches.Categories))
        {
            page.Add(TreeRowFactory<TDocument>.CreateBranch(category, groupsId));
            yield return null;
        }

        foreach (var step in AddElements(rowId, matches.Index, matches.Elements, page))
        {
            yield return step;
        }

        IReadOnlyList<IReadOnlyList<ElementEntry>> typeBranches = matches.ElementTypes.Count > 0 ? [matches.ElementTypes] : [];

        foreach (var elementTypes in page.Select(typeBranches))
        {
            page.Add(TreeRowFactory<TDocument>.CreateBranch(TreeRowId.Append(rowId, ElementTypesPart), "Element types", elementTypes.Count, elementTypes.Count));
        }
    }

    private IEnumerable<object?> AddElements(string rowId, ElementIndex<TDocument> index, IReadOnlyList<ElementEntry> entries, RowPage<TDocument> page)
    {
        foreach (var entry in page.Select(entries))
        {
            if (rows.CreateElement(entry, index, rowId, parentName: string.Empty, page.Batch) is { } row)
            {
                page.Add(row);
            }

            yield return null;
        }
    }

    private IEnumerable<object?> AddEntryPoints(IReadOnlyList<(EntryPoint EntryPoint, IReadOnlyList<EntryPoint> Level)> foundEntryPoints, RowPage<TDocument> page)
    {
        foreach (var (entryPoint, level) in page.Select(foundEntryPoints))
        {
            page.Add(rows.CreateEntryPoint(entryPoint, level, page.Batch));
            yield return null;
        }
    }

    private string GetDocumentId(DocumentMatches<TDocument> matches)
    {
        return documents.GetDocumentId(matches.Index.Document);
    }
}
