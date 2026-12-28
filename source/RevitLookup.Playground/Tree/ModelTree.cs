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
///     Represents the rows of the document and the application at one moment.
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
        Id = $"r:{grouping}";

        var roots = new List<TreeChild>();
        if (session.Document is { } document && document.Elements.Any())
        {
            roots.Add(document.ActiveView);
            roots.AddRange(CreateElementBranches(document, grouping));
            roots.Add(CreateBranch(Id, "Element types", (document.ElementTypes, static elementType => elementType.Category.Name)));
        }

        roots.Add(CreateApplicationBranch(session));
        Roots = roots;
    }

    /// <summary>
    ///     Gets the start of the identifiers of all rows.
    /// </summary>
    public string Id { get; }

    /// <summary>
    ///     Gets the active view, the elements, their types, and the objects of the application.
    /// </summary>
    public IReadOnlyList<TreeChild> Roots { get; }

    /// <summary>
    ///     Finds a branch.
    /// </summary>
    /// <param name="id">The identifier of the branch.</param>
    /// <returns>The branch, or <see langword="null" /> if the tree has none.</returns>
    public TreeBranch? FindBranch(string id)
    {
        return _branches.GetValueOrDefault(id);
    }

    private IEnumerable<TreeChild> CreateElementBranches(SampleDocument document, TreeGrouping grouping)
    {
        return grouping switch
        {
            TreeGrouping.Level => document.Elements
                .GroupBy(static element => element.Level)
                .OrderBy(static level => level.Key?.ElevationMeters ?? double.MaxValue)
                .Select(level => CreateBranch(Id, level.Key?.Name ?? "No level", (level, static element => element.Category.Name))),
            TreeGrouping.Class => CreateGroups(Id, document.Elements, static element => element.Type[(element.Type.LastIndexOf('.') + 1)..]),
            _ => CreateGroups(Id, document.Elements, static element => element.Category.Name)
        };
    }

    private TreeChild CreateApplicationBranch(SampleSession session)
    {
        var id = $"{Id}/{session.Root.Name}";

        return Add(new TreeBranch(id, session.Root.Name,
        [
            session.Application,
            session.UiApplication,
            Add(new TreeBranch($"{id}/Ribbon", "Ribbon", session.Ribbon.Select(CreateRibbonRow).ToArray())),
            CreateBranch(id, "Commands", session.Commands),
            CreateBranch(id, "Performance adviser", session.PerformanceRules),
            CreateBranch(id, "Updaters", session.Updaters),
            CreateBranch(id, "Schemas", session.Schemas),
            CreateBranch(id, "External services", session.ExternalServices)
        ]) { Item = session.Root });
    }

    private TreeChild CreateRibbonRow(SampleObject component)
    {
        var children = SampleRibbon.GetChildren(component);

        return children.Count > 0 ? Add(new TreeBranch($"{Id}/{component.Key}", component.Name, children.Select(CreateRibbonRow).ToArray()) { Item = component }) : component;
    }

    private TreeChild[] CreateGroups(string parentId, IEnumerable<SampleElement> elements, Func<SampleElement, string> getName)
    {
        return elements.GroupBy(getName)
            .OrderBy(static group => group.Key, StringComparer.OrdinalIgnoreCase)
            .Select(group => CreateBranch(parentId, group.Key, group))
            .ToArray();
    }

    private TreeChild CreateBranch(string parentId, string name, (IEnumerable<SampleElement> Elements, Func<SampleElement, string> GetName) groups)
    {
        var id = $"{parentId}/{name}";

        return Add(new TreeBranch(id, name, CreateGroups(id, groups.Elements, groups.GetName)));
    }

    private TreeChild CreateBranch(string parentId, string name, IEnumerable<SampleObject> items)
    {
        return Add(new TreeBranch($"{parentId}/{name}", name, items.Select(TreeChild (item) => item).ToArray()));
    }

    private TreeBranch Add(TreeBranch branch)
    {
        _branches.Add(branch.Id, branch);

        return branch;
    }
}
