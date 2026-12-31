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

using RevitLookup.Backend.Inspection;
using RevitLookup.Backend.Inspection.Elements;
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Backend.Inspection.Paths;
using RevitLookup.Contracts.Errors;
using RevitLookup.Contracts.Search;

namespace RevitLookup.Backend.Tree;

/// <summary>
///     Finds the rows that match a text.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="finder">The finder of the object at a path.</param>
/// <param name="documents">The documents of Revit.</param>
/// <param name="elements">The elements of the documents.</param>
/// <param name="entryPoints">The objects that the Revit API starts from.</param>
/// <remarks>Only the Revit thread calls the methods.</remarks>
internal sealed class TreeFinder<TDocument>(ObjectFinder<TDocument> finder, IRevitDocuments<TDocument> documents, IRevitElements<TDocument> elements, IRevitEntryPoints entryPoints) where TDocument : class
{
    /// <summary>
    ///     Finds a text in the whole tree.
    /// </summary>
    /// <param name="text">The text that a person entered.</param>
    /// <param name="indexes">The indexes of the open documents.</param>
    /// <returns>The steps of the request. The last step returns the result.</returns>
    /// <remarks>If no row matches, the text can be the path of an object.</remarks>
    public IEnumerable<SearchResult<TDocument>?> Find(string text, IReadOnlyList<ElementIndex<TDocument>> indexes)
    {
        var search = SearchText.Parse(text);
        var foundDocuments = new List<DocumentMatches<TDocument>>(indexes.Count);

        foreach (var index in indexes)
        {
            foreach (var matches in documents.WhileOpen(index.Document, FindElements(search, index)))
            {
                yield return null;

                if (matches is not null)
                {
                    foundDocuments.Add(matches);
                }
            }
        }

        var foundEntryPoints = new List<(EntryPoint EntryPoint, IReadOnlyList<EntryPoint> Level)>();

        if (search.HasNames)
        {
            foreach (var _ in FindEntryPoints(search, entryPoints.Root, foundEntryPoints))
            {
                yield return null;
            }
        }

        var result = new SearchResult<TDocument>
        {
            Text = text,
            Documents = foundDocuments,
            EntryPoints = foundEntryPoints
        };

        if (foundEntryPoints.Count == 0 && foundDocuments.TrueForAll(static matches => matches.IsEmpty))
        {
            foreach (var value in FindValue(text))
            {
                yield return null;
                result = result with { Value = value };
            }
        }

        yield return result;
    }

    private IEnumerable<DocumentMatches<TDocument>?> FindElements(SearchText search, ElementIndex<TDocument> index)
    {
        foreach (var _ in index.Update().Concat(index.Group(GroupScope.Categories)))
        {
            yield return null;
        }

        var foundElements = new List<ElementEntry>();
        var foundTypes = new List<ElementEntry>();
        var uniqueIds = search.UniqueIds.Select(uniqueId => elements.FindElementId(index.Document, uniqueId)).ToHashSet();

        foreach (var entry in index.Entries)
        {
            if (IsMatch(entry, index, search, uniqueIds))
            {
                var foundEntries = entry.Properties.IsType ? foundTypes : foundElements;
                foundEntries.Add(entry);
            }

            yield return null;
        }

        yield return new DocumentMatches<TDocument>(index)
        {
            Categories = [..index.GetGroups(GroupScope.Categories).Branches.Where(branch => search.MatchesGroup(branch.Key))],
            Elements = [..foundElements.OrderBy(static entry => entry.Properties.ElementId)],
            ElementTypes = [..foundTypes.OrderBy(static entry => entry.Properties.ElementId)]
        };
    }

    private bool IsMatch(ElementEntry entry, ElementIndex<TDocument> index, SearchText search, HashSet<long?> uniqueIds)
    {
        var elementId = entry.Properties.ElementId;

        return search.HasId(elementId)
               || uniqueIds.Contains(elementId)
               || (search.HasNames && search.MatchesName(index.GetName(entry)))
               || (search.HasIfcGuids && elements.FindElement(index.Document, elementId) is { } element && elements.GetIfcGuid(element) is { } ifcGuid && search.HasIfcGuid(ifcGuid));
    }

    private static IEnumerable<object?> FindEntryPoints(SearchText search, EntryPoint parent, List<(EntryPoint EntryPoint, IReadOnlyList<EntryPoint> Level)> foundEntryPoints)
    {
        var level = parent.GetChildren?.Invoke() ?? [];

        foreach (var entryPoint in level)
        {
            if (IsMatch(entryPoint, search))
            {
                foundEntryPoints.Add((entryPoint, level));
            }

            yield return null;

            foreach (var step in FindEntryPoints(search, entryPoint, foundEntryPoints))
            {
                yield return step;
            }
        }
    }

    private static bool IsMatch(EntryPoint entryPoint, SearchText search)
    {
        return entryPoint.Value is null
            ? search.MatchesGroup(entryPoint.Name)
            : search.MatchesName(entryPoint.Name) || (entryPoint.Alias is { } alias && search.MatchesName(alias));
    }

    private IEnumerable<InspectedSource<TDocument>?> FindValue(string path)
    {
        using var steps = finder.Find(path, documentId: null).GetEnumerator();

        while (MoveNext(steps))
        {
            yield return steps.Current;
        }
    }

    /// <summary>
    ///     Runs the next step of a path.
    /// </summary>
    /// <returns><see langword="false" /> after the last step, or if the text isn't a path of an object; otherwise, <see langword="true" />.</returns>
    private static bool MoveNext(IEnumerator<InspectedSource<TDocument>?> steps)
    {
        try
        {
            return steps.MoveNext();
        }
        catch (ContractException)
        {
            return false;
        }
    }
}
