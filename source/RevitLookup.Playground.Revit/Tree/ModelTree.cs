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
using RevitLookup.Backend.Inspection.EntryPoints;
using RevitLookup.Backend.Inspection.Objects;
using RevitLookup.Contracts.Tree;
using RevitLookup.Playground.Revit.Model.Elements;
using RevitLookup.Playground.Revit.Model.Session;

namespace RevitLookup.Playground.Revit.Tree;

/// <summary>
///     Represents the rows of the documents and of the running Revit at one moment.
/// </summary>
internal sealed class ModelTree
{
    private readonly Dictionary<string, TreeBranch> _branches = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="ModelTree" /> class.
    /// </summary>
    /// <param name="session">The session with the documents.</param>
    /// <param name="root">The running Revit with the objects that the Revit API starts from.</param>
    /// <param name="grouping">The property that groups the elements.</param>
    public ModelTree(SampleSession session, EntryPoint root, TreeGrouping grouping)
    {
        var id = $"r:{grouping}";

        Documents = [..session.Documents.Select(document => CreateDocumentBranch(id, document, grouping))];
        Revit = CreateBranch(id, root);
        Root = new TreeBranch(id, string.Empty, [..Documents.Select(TreeChild (document) => document.Branch), Revit]);
    }

    /// <summary>
    ///     Gets the branch with the open documents and the running Revit.
    /// </summary>
    public TreeBranch Root { get; }

    /// <summary>
    ///     Gets the open documents with the branches of the active view and of the groups.
    /// </summary>
    public IReadOnlyList<(SampleDocument Document, TreeBranch Branch)> Documents { get; }

    /// <summary>
    ///     Gets the branch with the objects that the Revit API starts from.
    /// </summary>
    public TreeBranch Revit { get; }

    /// <summary>
    ///     Finds a branch.
    /// </summary>
    /// <param name="id">The identifier of the branch.</param>
    /// <returns>The branch, or <see langword="null" /> if the tree has none.</returns>
    public TreeBranch? FindBranch(string id)
    {
        return _branches.GetValueOrDefault(id);
    }

    /// <summary>
    ///     Finds the place of each object, or of the element, the link, or the document that its path starts with.
    /// </summary>
    /// <param name="openObjects">The objects. A missing object is <see langword="null" />.</param>
    /// <returns>The rows from the first level, or an empty list if the tree contains neither.</returns>
    public IReadOnlyList<ObjectBranch> FindBranches(IReadOnlyList<InspectedSource<Document>?> openObjects)
    {
        var owners = openObjects.Select(FindOwner).ToArray();
        var rows = owners.OfType<object>().Distinct().ToDictionary(static owner => owner, static _ => (IReadOnlyList<BranchRow>)[]);
        AddRows(Root, [], rows, static branch => branch.Item);

        // In a grouping by category or level, an element type has no row, and the group with its elements replaces it
        if (rows.Any(static row => row is { Key: SampleElementType, Value.Count: 0 }))
        {
            AddRows(Root, [], rows, static branch => branch.ElementType);
        }

        return [..owners.Select(owner => new ObjectBranch { Rows = owner is null ? [] : rows[owner] })];
    }

    private object? FindOwner(InspectedSource<Document>? source)
    {
        if (source is null)
        {
            return null;
        }

        var pathStart = source.Path.Split('.', '[')[0];
        var document = source.Document?.m_proxy.Host;

        return document is not null && pathStart == nameof(Document) ? document
            : long.TryParse(pathStart, CultureInfo.InvariantCulture, out var elementId) ? document?.FindElement(elementId) is var element and not ProjectElement ? element : document
            : GetObjects(Revit).OfType<EntryPoint>().Where(entryPoint => entryPoint.Contains(source.Path)).MaxBy(static entryPoint => entryPoint.Path.Length);
    }

    /// <summary>
    ///     Adds the first place of each object below a branch.
    /// </summary>
    /// <remarks>The elements of the active view have their places in the groups.</remarks>
    private static void AddRows(TreeBranch parent, IReadOnlyList<BranchRow> parentRows, Dictionary<object, IReadOnlyList<BranchRow>> rows, Func<TreeBranch, object?> getObject)
    {
        foreach (var (index, child) in parent.Children.Index())
        {
            var item = child switch
            {
                TreeBranch childBranch => getObject.Invoke(childBranch),
                SampleElement element => element,
                EntryPoint entryPoint => entryPoint,
                InspectedSource<Document> => null
            };

            if (item is not null && rows.TryGetValue(item, out var itemRows) && itemRows.Count == 0)
            {
                rows[item] = CreateRows();
            }

            if (child is TreeBranch { Item: not SampleElement } branch)
            {
                AddRows(branch, CreateRows(), rows, getObject);
            }

            IReadOnlyList<BranchRow> CreateRows() => [..parentRows, new BranchRow { Index = index, RowId = parent.GetRowId(child) }];
        }
    }

    private static IEnumerable<object> GetObjects(TreeBranch branch)
    {
        return [.. branch.Item is { } item ? [item] : (IEnumerable<object>)[], .. branch.Children.SelectMany(static child => child is TreeBranch nestedBranch ? GetObjects(nestedBranch) : [child.Value!])];
    }

    private (SampleDocument Document, TreeBranch Branch) CreateDocumentBranch(string parentId, SampleDocument document, TreeGrouping grouping)
    {
        var id = $"{parentId}/{document.Id}";

        return (document, Add(new TreeBranch(id, document.Name, [CreateViewBranch(id, document), ..CreateGroups(id, document, grouping).Select(TreeChild (group) => group)]) { Item = document }));
    }

    private TreeBranch CreateViewBranch(string parentId, SampleDocument document)
    {
        var id = $"{parentId}/view";
        var view = document.ActiveView;
        var visibleElements = document.Elements.Where(element => element.Level?.Name == view.Name);

        return Add(new TreeBranch(id, view.Title, [..CreateCategories(id, visibleElements).Select(TreeChild (category) => category)])
        {
            Description = "Active view",
            Item = view
        });
    }

    private IReadOnlyList<TreeBranch> CreateGroups(string parentId, SampleDocument document, TreeGrouping grouping)
    {
        return grouping switch
        {
            TreeGrouping.Level =>
            [
                ..document.Elements
                    .GroupBy(static element => element.Level)
                    .OrderBy(static level => level.Key?.ElevationMeters ?? double.MaxValue)
                    .Select(level => CreateLevel(parentId, level.Key?.Name ?? "No level", [..level]))
            ],
            TreeGrouping.Class =>
            [
                ..document.Elements
                    .Concat(document.ElementTypes)
                    .GroupBy(static element => element.Object.GetType().Name)
                    .OrderBy(static elementClass => elementClass.Key, StringComparer.OrdinalIgnoreCase)
                    .Select(elementClass => CreateGroup(parentId, elementClass.Key, [..elementClass]))
            ],
            _ => CreateCategories(parentId, document.Elements)
        };
    }

    private TreeBranch CreateLevel(string parentId, string name, IReadOnlyList<SampleElement> elements)
    {
        var id = $"{parentId}/{name}";

        return Add(new TreeBranch(id, name, [..CreateCategories(id, elements).Select(TreeChild (category) => category)]) { Description = TreeBranch.FormatCount(elements.Count) });
    }

    private IReadOnlyList<TreeBranch> CreateCategories(string parentId, IEnumerable<SampleElement> elements)
    {
        return
        [
            ..elements
                .GroupBy(static element => element.Category.Name)
                .OrderBy(static category => category.Key, StringComparer.OrdinalIgnoreCase)
                .Select(category => CreateGroup(parentId, category.Key, [..category]))
        ];
    }

    /// <summary>
    ///     Creates a group with a branch for each type. The elements without a type follow the branches.
    /// </summary>
    private TreeBranch CreateGroup(string parentId, string name, IReadOnlyList<SampleElement> elements)
    {
        var id = $"{parentId}/{name}";
        var elementsByType = elements.ToLookup(static element => element.ElementType?.Name);

        var types = elementsByType
            .Where(static type => type.Key is not null)
            .OrderBy(static type => type.Key, StringComparer.OrdinalIgnoreCase)
            .Select(TreeChild (type) => CreateType(id, type.Key!, [..type.OrderBy(static element => element.Id)]));

        var elementsWithoutType = elementsByType[null]
            .OrderBy(static element => element.Title, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static element => element.Id)
            .Select(TreeChild (element) => element);

        return Add(new TreeBranch(id, name, [..types, ..elementsWithoutType]) { Description = TreeBranch.FormatCount(elements.Count) });
    }

    private TreeBranch CreateType(string parentId, string name, IReadOnlyList<SampleElement> elements)
    {
        return Add(new TreeBranch($"{parentId}/{name}", name, [..elements.Select(TreeChild (element) => element)]) { Description = TreeBranch.FormatCount(elements.Count), ElementType = elements[0].ElementType });
    }

    private TreeBranch CreateBranch(string parentId, EntryPoint entryPoint)
    {
        var id = $"{parentId}/{entryPoint.Path}";
        TreeChild[] children = [.. entryPoint.GetChildren!.Invoke().Select(TreeChild (child) => child.GetChildren is null ? child : CreateBranch(id, child))];

        return Add(new TreeBranch(id, entryPoint.Name, children)
        {
            Description = parentId.Contains('/') ? TreeBranch.FormatCount(children.Length, entryPoint.ChildLabel) : null,
            Item = entryPoint.Value is null ? null : entryPoint
        });
    }

    private TreeBranch Add(TreeBranch branch)
    {
        _branches.Add(branch.Id, branch);

        return branch;
    }
}
