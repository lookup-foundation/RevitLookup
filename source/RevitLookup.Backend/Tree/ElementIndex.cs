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
using RevitLookup.Contracts.Tree;

namespace RevitLookup.Backend.Tree;

/// <summary>
///     Represents the groups of the elements of one document.
/// </summary>
/// <typeparam name="TDocument">The type of a document.</typeparam>
/// <param name="document">The document.</param>
/// <param name="model">The model that finds the elements.</param>
/// <param name="elements">The reader of the properties.</param>
/// <remarks>
///     <para>The index reads the properties of an element once. After a change of the document, it reads only the changed elements.</para>
///     <para>If a request ends before the last step, the next request continues with the remaining elements.</para>
///     <para>Only the Revit thread calls the methods.</para>
/// </remarks>
internal sealed class ElementIndex<TDocument>(TDocument document, IRevitModel<TDocument> model, IRevitElements<TDocument> elements) where TDocument : class
{
    private readonly Dictionary<long, string> _categoryNames = [];
    private readonly HashSet<long> _changedElements = [];
    private readonly HashSet<long> _changedTypes = [];
    private readonly Dictionary<long, ElementEntry> _entries = [];
    private readonly Dictionary<GroupScope, ElementBranch> _groups = [];

    private Queue<long>? _remainingElements;

    /// <summary>
    ///     Gets the document.
    /// </summary>
    public TDocument Document => document;

    /// <summary>
    ///     Gets the elements and their types.
    /// </summary>
    public IReadOnlyCollection<ElementEntry> Entries => _entries.Values;

    /// <summary>
    ///     Marks elements that the next call of <see cref="Update" /> reads again.
    /// </summary>
    /// <param name="elementIds">The IDs of the added, the modified, and the deleted elements.</param>
    public void Invalidate(IEnumerable<long> elementIds)
    {
        // Before the first request, the index contains no element
        if (_remainingElements is not null)
        {
            _changedElements.UnionWith(elementIds);
        }
    }

    /// <summary>
    ///     Reads the elements that the index doesn't contain and the changed ones.
    /// </summary>
    /// <returns>The steps of the request. A step reads one element.</returns>
    public IEnumerable<object?> Update()
    {
        if (_remainingElements is null)
        {
            _remainingElements = new Queue<long>(elements.GetElementIds(document));
            yield return null;
        }

        if (_changedElements.Count > 0)
        {
            foreach (var elementId in _changedElements)
            {
                _remainingElements.Enqueue(elementId);
            }

            _changedElements.Clear();
            _categoryNames.Clear();
            _groups.Clear();
        }

        while (_remainingElements.Count > 0)
        {
            Read(_remainingElements.Dequeue());
            yield return null;
        }

        ResetInstanceNames();
    }

    /// <summary>
    ///     Groups the elements of a scope.
    /// </summary>
    /// <param name="scope">The elements and the property of the first level.</param>
    /// <returns>The steps of the request. After the last one, <see cref="GetGroups" /> returns the groups.</returns>
    public IEnumerable<object?> Group(GroupScope scope)
    {
        if (_groups.ContainsKey(scope))
        {
            yield break;
        }

        var root = new ElementBranch(string.Empty, parent: null);

        foreach (var entry in GetEntries(scope))
        {
            if (IsGrouped(entry, scope))
            {
                GetBranch(entry, root, scope.Grouping).Add(entry);
            }

            yield return null;
        }

        _groups[scope] = root;
    }

    /// <summary>
    ///     Returns the groups of a scope.
    /// </summary>
    /// <param name="scope">The elements and the property of the first level.</param>
    /// <returns>The branch that contains the groups.</returns>
    public ElementBranch GetGroups(GroupScope scope)
    {
        return _groups[scope];
    }

    /// <summary>
    ///     Finds the place of an element in the groups of a scope.
    /// </summary>
    /// <param name="elementId">The ID of the element.</param>
    /// <param name="scope">The elements and the property of the first level.</param>
    /// <returns>The element and the branch that contains it, or <see langword="null" /> if the groups don't contain the element.</returns>
    public (ElementEntry Entry, ElementBranch Branch)? Find(long elementId, GroupScope scope)
    {
        return _entries.TryGetValue(elementId, out var entry) && IsGrouped(entry, scope) ? (entry, GetBranch(entry, _groups[scope], scope.Grouping)) : null;
    }

    /// <summary>
    ///     Finds the group with the elements of a type.
    /// </summary>
    /// <param name="typeId">The ID of the element type.</param>
    /// <param name="scope">The elements and the property of the first level.</param>
    /// <returns>The first group in the order of the rows, or <see langword="null" /> if the scope contains no element of the type.</returns>
    public ElementBranch? FindTypeBranch(long typeId, GroupScope scope)
    {
        if (!_entries.TryGetValue(typeId, out var elementType) || !elementType.Properties.IsType)
        {
            return null;
        }

        var name = GetName(elementType);

        return _groups[scope].GetDescendants().FirstOrDefault(branch => branch.IsElementType && branch.Key == name && branch.Elements.Any(entry => entry.Properties.TypeId == typeId));
    }

    /// <summary>
    ///     Sorts the elements of a branch.
    /// </summary>
    /// <param name="branch">The branch.</param>
    /// <returns>The steps of the request. A step reads the name of one element.</returns>
    public IEnumerable<object?> Sort(ElementBranch branch)
    {
        if (branch.IsSorted)
        {
            yield break;
        }

        if (!branch.IsElementType)
        {
            foreach (var entry in branch.Elements)
            {
                GetName(entry);
                yield return null;
            }
        }

        branch.Sort();
    }

    /// <summary>
    ///     Returns the name of an element.
    /// </summary>
    /// <param name="entry">The element.</param>
    /// <returns>The name, or an empty string if the element has none.</returns>
    public string GetName(ElementEntry entry)
    {
        return entry.Name ??= model.FindElement(document, entry.Properties.ElementId) is { } element ? model.GetElementName(element) : string.Empty;
    }

    private IEnumerable<ElementEntry> GetEntries(GroupScope scope)
    {
        if (scope.ViewId is not { } viewId)
        {
            return _entries.Values;
        }

        return elements.GetVisibleElementIds(document, viewId)
            .Select(elementId => _entries.GetValueOrDefault(elementId))
            .OfType<ElementEntry>();
    }

    private void Read(long elementId)
    {
        var isKnown = _entries.Remove(elementId);

        if (elements.ReadProperties(document, elementId) is not { } properties)
        {
            return;
        }

        _entries.Add(elementId, new ElementEntry(properties));

        if (isKnown && properties.IsType)
        {
            _changedTypes.Add(elementId);
        }
    }

    /// <summary>
    ///     Removes the names of the elements whose type changed.
    /// </summary>
    /// <remarks>The name of an element can repeat the name of its type.</remarks>
    private void ResetInstanceNames()
    {
        if (_changedTypes.Count == 0)
        {
            return;
        }

        foreach (var entry in _entries.Values)
        {
            if (entry.Properties.TypeId is { } typeId && _changedTypes.Contains(typeId))
            {
                entry.Name = null;
            }
        }

        _changedTypes.Clear();
    }

    private static bool IsGrouped(ElementEntry entry, GroupScope scope)
    {
        // An element type belongs to no level, and its category contains the elements of the type
        return !entry.Properties.IsType || scope.Grouping is TreeGrouping.Class;
    }

    private ElementBranch GetBranch(ElementEntry entry, ElementBranch root, TreeGrouping grouping)
    {
        var branch = grouping switch
        {
            TreeGrouping.Level => GetCategoryBranch(entry, GetLevelBranch(entry, root)),
            TreeGrouping.Class => GetClassBranch(entry, root),
            _ => GetCategoryBranch(entry, root)
        };

        return GetTypeBranch(entry, branch);
    }

    private ElementBranch GetCategoryBranch(ElementEntry entry, ElementBranch parent)
    {
        var name = entry.Properties.CategoryId is { } categoryId ? GetCategoryName(categoryId) : string.Empty;

        return parent.FindBranch(name) ?? parent.AddBranch(new ElementBranch(name, parent)
        {
            Name = name.Length > 0 ? name : "No category",
            Order = name.Length > 0 ? 0 : 1
        });
    }

    private ElementBranch GetLevelBranch(ElementEntry entry, ElementBranch parent)
    {
        var level = entry.Properties.LevelId is { } levelId ? _entries.GetValueOrDefault(levelId) : null;
        var name = level is null ? string.Empty : GetName(level);

        return parent.FindBranch(name) ?? parent.AddBranch(new ElementBranch(name, parent)
        {
            Name = name.Length > 0 ? name : "No level",
            Order = level is not null && model.FindElement(document, level.Properties.ElementId) is { } element ? elements.GetElevation(element) : double.PositiveInfinity
        });
    }

    private static ElementBranch GetClassBranch(ElementEntry entry, ElementBranch parent)
    {
        var name = entry.Properties.Class.Name;

        return parent.FindBranch(name) ?? parent.AddBranch(new ElementBranch(name, parent));
    }

    /// <summary>
    ///     Returns the branch of the type, or the parent if the element has no type with a name.
    /// </summary>
    private ElementBranch GetTypeBranch(ElementEntry entry, ElementBranch parent)
    {
        var elementType = entry.Properties.TypeId is { } typeId ? _entries.GetValueOrDefault(typeId) : null;
        var name = elementType is null ? string.Empty : GetName(elementType);

        if (name.Length == 0)
        {
            return parent;
        }

        return parent.FindBranch(name) ?? parent.AddBranch(new ElementBranch(name, parent) { IsElementType = true });
    }

    private string GetCategoryName(long categoryId)
    {
        if (!_categoryNames.TryGetValue(categoryId, out var name))
        {
            _categoryNames[categoryId] = name = elements.GetCategoryName(document, categoryId) ?? string.Empty;
        }

        return name;
    }
}
