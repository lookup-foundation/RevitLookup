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
using RevitLookup.Contracts.Search;
using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.Tree;

/// <summary>
///     Represents the rows that match a text at one moment.
/// </summary>
internal sealed class FoundTree
{
    private const string IdStart = "f:";

    private readonly Dictionary<string, TreeBranch> _branches = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="FoundTree" /> class.
    /// </summary>
    /// <param name="text">The text that a person entered.</param>
    /// <param name="tree">The rows with the categories and the objects of Revit.</param>
    /// <param name="findByPath">The function that finds the object at a path.</param>
    public FoundTree(string text, ModelTree tree, Func<string, InspectedSource<Document>?> findByPath)
    {
        var id = IdStart + Uri.EscapeDataString(text);
        var search = SearchText.Parse(text);
        var rows = new List<TreeChild>();

        if (tree.Documents is [var singleDocument])
        {
            rows.AddRange(FindRows(id, singleDocument.Document, singleDocument.Branch, search));
        }
        else
        {
            foreach (var (document, branch) in tree.Documents)
            {
                var documentId = $"{id}/{document.Id}";

                if (FindRows(documentId, document, branch, search) is { Count: > 0 } documentRows)
                {
                    rows.Add(Add(new TreeBranch(documentId, document.Name, documentRows) { Item = document }));
                }
            }
        }

        TreeChild[] revitObjects = [..tree.Revit.Children.SelectMany(child => FindRevitObjects(child, search))];

        if (revitObjects.Length > 0)
        {
            rows.Add(Add(new TreeBranch($"{id}/revit", tree.Revit.Name, revitObjects) { Item = tree.Revit.Item }));
        }

        if (rows.Count == 0 && findByPath.Invoke(text) is { } source)
        {
            rows.Add(source);
        }

        Root = new TreeBranch(id, string.Empty, rows);
    }

    /// <summary>
    ///     Gets the branch with the found rows.
    /// </summary>
    public TreeBranch Root { get; }

    /// <summary>
    ///     Finds a branch.
    /// </summary>
    /// <param name="id">The identifier of the branch.</param>
    /// <returns>The branch, or <see langword="null" /> if the result has none.</returns>
    public TreeBranch? FindBranch(string id)
    {
        return _branches.GetValueOrDefault(id);
    }

    /// <summary>
    ///     Returns the text of the search from the identifier of a row.
    /// </summary>
    /// <param name="rowId">The identifier of the row.</param>
    /// <returns>The text, or <see langword="null" /> if the row doesn't belong to a search.</returns>
    public static string? FindText(string rowId)
    {
        return rowId.StartsWith(IdStart, StringComparison.Ordinal) ? Uri.UnescapeDataString(rowId[IdStart.Length..].Split('/')[0]) : null;
    }

    /// <summary>
    ///     Finds the categories, the elements, and the types of a document.
    /// </summary>
    private IReadOnlyList<TreeChild> FindRows(string parentId, SampleDocument document, TreeBranch branch, SearchText search)
    {
        var categories = branch.Children.Where(child => child is TreeBranch { Item: null } category && search.MatchesGroup(category.Name));
        var elements = FindElements(document.Elements, search).Select(TreeChild (element) => element);
        TreeChild[] elementTypes = [..FindElements(document.ElementTypes, search).Select(TreeChild (elementType) => elementType)];
        TreeChild[] typeBranches = elementTypes.Length == 0 ? [] : [Add(new TreeBranch($"{parentId}/types", "Element types", elementTypes) { Description = TreeBranch.FormatCount(elementTypes.Length) })];

        return [..categories, ..elements, ..typeBranches];
    }

    private TreeBranch Add(TreeBranch branch)
    {
        _branches.Add(branch.Id, branch);

        return branch;
    }

    private static IEnumerable<SampleElement> FindElements(IEnumerable<SampleElement> elements, SearchText search)
    {
        return elements.Where(element => IsMatch(element, search)).OrderBy(static element => element.Id);
    }

    private static bool IsMatch(SampleElement element, SearchText search)
    {
        return search.HasId(element.Id)
               || search.MatchesName(element.Title)
               || (search.UniqueIds.Count > 0 && search.UniqueIds.Contains(element.UniqueId))
               || (search.HasIfcGuids && search.HasIfcGuid(element.IfcGuid));
    }

    private static IEnumerable<TreeChild> FindRevitObjects(TreeChild child, SearchText search)
    {
        return child switch
        {
            TreeBranch branch => IsMatch(branch, search) ? branch.Children.SelectMany(nestedChild => FindRevitObjects(nestedChild, search)).Prepend(branch) : branch.Children.SelectMany(nestedChild => FindRevitObjects(nestedChild, search)),
            EntryPoint entryPoint => IsMatch(entryPoint, search) ? [entryPoint] : [],
            _ => []
        };
    }

    private static bool IsMatch(TreeBranch branch, SearchText search)
    {
        return search.MatchesGroup(branch.Name) || (branch.Item is EntryPoint entryPoint && IsMatch(entryPoint, search));
    }

    private static bool IsMatch(EntryPoint entryPoint, SearchText search)
    {
        return search.MatchesName(entryPoint.Name) || (entryPoint.Alias is { } alias && search.MatchesName(alias));
    }
}
