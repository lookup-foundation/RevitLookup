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

namespace RevitLookup.Backend.Tree;

/// <summary>
///     Represents the elements with the same category, level, class, or type.
/// </summary>
/// <param name="key">The name of the group, or an empty string for the elements without one.</param>
/// <param name="parent">The branch that contains the group, or <see langword="null" /> for the root.</param>
internal sealed class ElementBranch(string key, ElementBranch? parent)
{
    private readonly Dictionary<string, ElementBranch> _branches = [];
    private readonly List<ElementEntry> _elements = [];

    /// <summary>
    ///     Gets the name of the group, or an empty string for the elements without one.
    /// </summary>
    public string Key { get; } = key;

    /// <summary>
    ///     Gets the name of the row.
    /// </summary>
    public string Name { get; init; } = key;

    /// <summary>
    ///     Gets the branch that contains the group, or <see langword="null" /> for the root.
    /// </summary>
    public ElementBranch? Parent { get; } = parent;

    /// <summary>
    ///     Gets or initializes the number that sorts the branch before its name.
    /// </summary>
    public double Order { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the elements have the same type.
    /// </summary>
    public bool IsElementType { get; init; }

    /// <summary>
    ///     Gets the number of the elements in the branch and in its nested branches.
    /// </summary>
    public int ElementCount { get; private set; }

    /// <summary>
    ///     Gets the number of the nested branches and of the elements without one.
    /// </summary>
    public int ChildCount => _branches.Count + _elements.Count;

    /// <summary>
    ///     Gets the elements that belong to no nested branch.
    /// </summary>
    public IReadOnlyList<ElementEntry> Elements => _elements;

    /// <summary>
    ///     Gets a value indicating whether <see cref="Elements" /> are in the order of the rows.
    /// </summary>
    public bool IsSorted { get; private set; }

    /// <summary>
    ///     Gets the nested branches in the order of the rows.
    /// </summary>
    public IReadOnlyList<ElementBranch> Branches => field ??=
    [
        .._branches.Values
            .OrderBy(static branch => branch.Order)
            .ThenBy(static branch => branch.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(static branch => branch.Name, StringComparer.Ordinal)
    ];

    /// <summary>
    ///     Finds a nested branch.
    /// </summary>
    /// <param name="branchKey">The name of the group.</param>
    /// <returns>The branch, or <see langword="null" /> if no element has the name of the group.</returns>
    public ElementBranch? FindBranch(string branchKey)
    {
        return _branches.GetValueOrDefault(branchKey);
    }

    /// <summary>
    ///     Finds a branch at any depth.
    /// </summary>
    /// <param name="keys">The names of the groups from the first level to the branch.</param>
    /// <returns>The branch, or <see langword="null" /> if the tree has none.</returns>
    public ElementBranch? Find(IEnumerable<string> keys)
    {
        return keys.Aggregate<string, ElementBranch?>(this, static (branch, key) => branch?.FindBranch(key));
    }

    /// <summary>
    ///     Returns the branches at each depth in the order of the rows.
    /// </summary>
    /// <returns>The branches. A branch precedes its nested branches.</returns>
    public IEnumerable<ElementBranch> GetDescendants()
    {
        return Branches.SelectMany(static branch => branch.GetDescendants().Prepend(branch));
    }

    /// <summary>
    ///     Returns the place of a nested branch in the order of the rows.
    /// </summary>
    /// <param name="branch">The branch.</param>
    /// <returns>The number of rows before the branch.</returns>
    public int GetIndex(ElementBranch branch)
    {
        return Branches.TakeWhile(neighbor => neighbor != branch).Count();
    }

    /// <summary>
    ///     Returns the place of an element in the order of the rows.
    /// </summary>
    /// <param name="element">The element of the sorted branch.</param>
    /// <returns>The number of rows before the element. The nested branches are before the elements.</returns>
    public int GetIndex(ElementEntry element)
    {
        return _branches.Count + _elements.IndexOf(element);
    }

    /// <summary>
    ///     Adds a nested branch.
    /// </summary>
    /// <param name="branch">The branch.</param>
    /// <returns>The added branch.</returns>
    public ElementBranch AddBranch(ElementBranch branch)
    {
        _branches.Add(branch.Key, branch);

        return branch;
    }

    /// <summary>
    ///     Adds an element.
    /// </summary>
    /// <param name="element">The element.</param>
    public void Add(ElementEntry element)
    {
        _elements.Add(element);

        for (var branch = this; branch is not null; branch = branch.Parent)
        {
            branch.ElementCount++;
        }
    }

    /// <summary>
    ///     Sorts the elements without a nested branch by their names and their IDs.
    /// </summary>
    /// <remarks>The elements of one type usually have the same name, and their IDs sort them.</remarks>
    public void Sort()
    {
        _elements.Sort(IsElementType ? CompareIds : CompareNames);
        IsSorted = true;
    }

    private static int CompareNames(ElementEntry left, ElementEntry right)
    {
        var order = string.Compare(left.Name, right.Name, StringComparison.OrdinalIgnoreCase);

        return order == 0 ? CompareIds(left, right) : order;
    }

    private static int CompareIds(ElementEntry left, ElementEntry right)
    {
        return left.Properties.ElementId.CompareTo(right.Properties.ElementId);
    }
}
