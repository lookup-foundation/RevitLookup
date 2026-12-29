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

namespace RevitLookup.Playground.Revit.Tree;

/// <summary>
///     Represents a row that contains other rows.
/// </summary>
/// <param name="id">The names of the row and its parents, which no other row of the tree has.</param>
/// <param name="name">The name of the row.</param>
/// <param name="children">The branches and the objects.</param>
internal sealed class TreeBranch(string id, string name, IReadOnlyList<TreeChild> children)
{
    /// <summary>
    ///     Gets the names of the row and its parents, which no other row of the tree has.
    /// </summary>
    public string Id => id;

    /// <summary>
    ///     Gets the name of the row.
    /// </summary>
    public string Name => name;

    /// <summary>
    ///     Gets the branches and the objects.
    /// </summary>
    public IReadOnlyList<TreeChild> Children => children;

    /// <summary>
    ///     Gets or initializes the text at the right edge of the row, or <see langword="null" /> if the row has none.
    /// </summary>
    public string? Description { get; init; }

    /// <summary>
    ///     Gets or initializes the document, the element, or the entry point that the row opens, or <see langword="null" /> if the row only groups other rows.
    /// </summary>
    public object? Item { get; init; }

    /// <summary>
    ///     Gets or initializes the type of the elements in the branch, or <see langword="null" /> if the branch doesn't group elements by their type.
    /// </summary>
    public SampleElement? ElementType { get; init; }

    /// <summary>
    ///     Returns the objects of the branch and of the branches that only group other rows.
    /// </summary>
    /// <returns>The objects in the order of the rows.</returns>
    public IEnumerable<object> GetObjects()
    {
        return children.SelectMany(static child => child switch
        {
            TreeBranch { Item: { } branchItem } => [branchItem],
            TreeBranch branch => branch.GetObjects(),
            SampleElement element => [element],
            EntryPoint entryPoint => [entryPoint],
            InspectedSource<Document> source => [source]
        });
    }

    /// <summary>
    ///     Returns the branches that only group other rows.
    /// </summary>
    /// <returns>Each branch directly below this one with the number of its objects.</returns>
    public IEnumerable<ObjectGroup> GetGroups()
    {
        foreach (var child in children)
        {
            if (child is TreeBranch { Item: null } branch)
            {
                yield return new ObjectGroup { RowId = branch.Id, Name = branch.Name, ObjectCount = branch.GetObjects().Count() };
            }
        }
    }

    /// <summary>
    ///     Returns the identifier of a row in the branch.
    /// </summary>
    /// <param name="child">The branch or the object.</param>
    /// <returns>The names of the row and its parents.</returns>
    public string GetRowId(TreeChild child)
    {
        return child switch
        {
            TreeBranch branch => branch.Id,
            SampleElement element => $"{Id}/{element.Id}",
            EntryPoint entryPoint => $"{Id}/{entryPoint.Path}",
            InspectedSource<Document> source => $"{Id}/{source.Path}"
        };
    }

    /// <summary>
    ///     Formats the number of the objects in a branch.
    /// </summary>
    /// <param name="count">The number of the objects.</param>
    /// <param name="label">The word for one object, or <see langword="null" /> to format only the number.</param>
    /// <returns>The text, for example <c>1,204</c> or <c>10 tabs</c>.</returns>
    public static string FormatCount(int count, string? label = null)
    {
        var number = count.ToString("N0", CultureInfo.InvariantCulture);

        return label is null ? number : count == 1 ? $"{number} {label}" : $"{number} {label}s";
    }
}
