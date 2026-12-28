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

using RevitLookup.Contracts.Tree;
using RevitLookup.Playground.Model;
using RevitLookup.Playground.Model.Elements;
using RevitLookup.Playground.Model.Session;

namespace RevitLookup.Playground.Tree;

/// <summary>
///     Represents the rows of the document and of the running Revit at one moment.
/// </summary>
internal sealed class ModelTree
{
    private readonly Dictionary<string, TreeBranch> _branches = [];

    /// <summary>
    ///     Initializes a new instance of the <see cref="ModelTree" /> class.
    /// </summary>
    /// <param name="session">The session with the document.</param>
    /// <param name="grouping">The property that groups the elements.</param>
    public ModelTree(SampleSession session, TreeGrouping grouping)
    {
        var id = $"r:{grouping}";
        var rows = new List<TreeChild>();

        if (session.Document is { } document)
        {
            Groups = CreateGroups(id, document, grouping);
            rows.Add(CreateViewBranch(id, document));

            foreach (var group in Groups)
            {
                rows.Add(group);
            }
        }

        Revit = CreateRevitBranch(id, session);
        rows.Add(Revit);
        Root = new TreeBranch(id, string.Empty, rows);
    }

    /// <summary>
    ///     Gets the branch with the active view, the groups of the elements, and the running Revit.
    /// </summary>
    public TreeBranch Root { get; }

    /// <summary>
    ///     Gets the groups of the elements, or an empty list if no document is open.
    /// </summary>
    public IReadOnlyList<TreeBranch> Groups { get; } = [];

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

    private TreeBranch CreateViewBranch(string parentId, SampleDocument document)
    {
        var id = $"{parentId}/view";
        var view = document.ActiveView;
        var visibleElements = document.Elements.Where(element => element.Level?.Name == view.Name);

        return Add(new TreeBranch(id, view.Name, [..CreateCategories(id, visibleElements).Select(TreeChild (category) => category)])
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
                    .GroupBy(static element => element.Type[(element.Type.LastIndexOf('.') + 1)..])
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
            .OrderBy(static element => element.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static element => element.Id)
            .Select(TreeChild (element) => element);

        return Add(new TreeBranch(id, name, [..types, ..elementsWithoutType]) { Description = TreeBranch.FormatCount(elements.Count) });
    }

    private TreeBranch CreateType(string parentId, string name, IReadOnlyList<TreeChild> elements)
    {
        return Add(new TreeBranch($"{parentId}/{name}", name, elements) { Description = TreeBranch.FormatCount(elements.Count) });
    }

    private TreeBranch CreateRevitBranch(string parentId, SampleSession session)
    {
        var id = $"{parentId}/{session.Root.Name}";

        return Add(new TreeBranch(id, session.Root.Name,
        [
            session.Application,
            session.UiApplication,
            session.UiControlledApplication,
            CreateBranch(id, "UI components", session.ComponentManager, "tab", [..session.Ribbon.Select(CreateTab)]),
            CreateBranch(id, "Commands", session.Commands),
            CreateBranch(id, "Performance adviser", session.PerformanceAdviser, "rule", [..session.PerformanceRules.Select(TreeChild (rule) => rule)]),
            CreateBranch(id, "Updaters", session.Updaters),
            CreateBranch(id, "Schemas", session.Schemas),
            CreateBranch(id, "External services", session.ExternalServices)
        ]) { Item = session.Root });

        TreeChild CreateTab(SampleObject tab)
        {
            return CreateComponent(tab, "panel", [..SampleRibbon.GetChildren(tab).Select(CreatePanel)]);
        }

        TreeChild CreatePanel(SampleObject panel)
        {
            return CreateComponent(panel, "button", [..SampleRibbon.GetChildren(panel).Select(TreeChild (button) => button)]);
        }

        TreeBranch CreateComponent(SampleObject component, string childLabel, IReadOnlyList<TreeChild> children)
        {
            return Add(new TreeBranch($"{id}/{component.Key}", component.Name, children) { Description = TreeBranch.FormatCount(children.Count, childLabel), Item = component });
        }
    }

    private TreeBranch CreateBranch(string parentId, string name, IReadOnlyList<SampleObject> items)
    {
        return Add(new TreeBranch($"{parentId}/{name}", name, [..items.Select(TreeChild (item) => item)]) { Description = TreeBranch.FormatCount(items.Count) });
    }

    private TreeBranch CreateBranch(string parentId, string name, SampleObject item, string childLabel, IReadOnlyList<TreeChild> children)
    {
        return Add(new TreeBranch($"{parentId}/{name}", name, children) { Description = TreeBranch.FormatCount(children.Count, childLabel), Item = item });
    }

    private TreeBranch Add(TreeBranch branch)
    {
        _branches.Add(branch.Id, branch);

        return branch;
    }
}
