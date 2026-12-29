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

namespace RevitLookup.Backend.Inspection.EntryPoints;

/// <summary>
///     Represents an object that the Revit API starts from, or a group of these objects.
/// </summary>
/// <param name="Name">The name in the tree.</param>
/// <param name="Path">The path that opens the object. No other entry point has the same one.</param>
internal sealed record EntryPoint(string Name, string Path)
{
    /// <summary>
    ///     Gets or initializes the object, or <see langword="null" /> for a group.
    /// </summary>
    public object? Value { get; init; }

    /// <summary>
    ///     Gets or initializes another text that a search finds, for example the name in the Revit API.
    /// </summary>
    public string? Alias { get; init; }

    /// <summary>
    ///     Gets or initializes the word for one child, for example <c>tab</c>, or <see langword="null" /> if the number of children doesn't describe the object.
    /// </summary>
    public string? ChildLabel { get; init; }

    /// <summary>
    ///     Gets or initializes the path of the collection with the children, or <see langword="null" /> if the paths of the children start with <see cref="Path" />.
    /// </summary>
    public string? ChildPath { get; init; }

    /// <summary>
    ///     Gets or initializes the function that lists the children, or <see langword="null" /> if the entry point has none.
    /// </summary>
    public Func<IReadOnlyList<EntryPoint>>? GetChildren { get; init; }

    /// <summary>
    ///     Checks whether a path starts with the entry point or with its children.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns><see langword="true" /> if the path starts with <see cref="Path" /> or <see cref="ChildPath" />; otherwise, <see langword="false" />.</returns>
    public bool Contains(string path)
    {
        return IsStart(Path) || (ChildPath is not null && IsStart(ChildPath));

        bool IsStart(string start)
        {
            return path.StartsWith(start, StringComparison.Ordinal) && (path.Length == start.Length || path[start.Length] is '.' or '[');
        }
    }

    /// <summary>
    ///     Finds the entry point at a path.
    /// </summary>
    /// <param name="path">The path.</param>
    /// <returns>This entry point or one of the nested ones, or <see langword="null" /> if none has the path.</returns>
    /// <remarks>The path of a tab, a panel, or a button starts with the path of its parent.</remarks>
    public EntryPoint? Find(string path)
    {
        var entryPoint = this;

        while (entryPoint is not null && entryPoint.Path != path)
        {
            var children = entryPoint.GetChildren?.Invoke() ?? [];
            entryPoint = children.FirstOrDefault(child => path == child.Path || path.StartsWith($"{child.Path}[", StringComparison.Ordinal));
        }

        return entryPoint;
    }
}
