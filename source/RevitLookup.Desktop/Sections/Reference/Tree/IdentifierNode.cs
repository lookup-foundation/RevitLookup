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
using RevitLookup.Desktop.Sections.Reference.Identifiers;

namespace RevitLookup.Desktop.Sections.Reference.Tree;

/// <summary>
///     Represents a row of the tree: all identifiers, the identifiers of a class, or one of them.
/// </summary>
internal sealed class IdentifierNode
{
    private readonly bool _hasChildren;

    /// <summary>
    ///     Initializes a new instance of the <see cref="IdentifierNode" /> class for several identifiers.
    /// </summary>
    /// <param name="name">The name of the row.</param>
    /// <param name="identifiers">The identifiers.</param>
    /// <param name="hasChildren"><see langword="true" /> to add a row for each identifier; otherwise, <see langword="false" />.</param>
    public IdentifierNode(string name, IReadOnlyList<IdentifierRow> identifiers, bool hasChildren)
    {
        _hasChildren = hasChildren;
        Name = name;
        Identifiers = identifiers;
        CountText = identifiers.Count.ToString("N0", CultureInfo.InvariantCulture);
    }

    private IdentifierNode(IdentifierNode parent, IdentifierRow identifier)
    {
        Parent = parent;
        Name = identifier.Name;
        Identifiers = [identifier];
        Identifier = identifier;
    }

    /// <summary>
    ///     Gets the name of the row.
    /// </summary>
    public string Name { get; }

    /// <summary>
    ///     Gets the number of the identifiers, or <see langword="null" /> for a row with one identifier.
    /// </summary>
    public string? CountText { get; }

    /// <summary>
    ///     Gets the row above, or <see langword="null" /> for a row of the first level.
    /// </summary>
    public IdentifierNode? Parent { get; }

    /// <summary>
    ///     Gets a value indicating whether the identifiers of the row can belong to several classes.
    /// </summary>
    public bool CanHaveMultipleClasses => Parent is null && !_hasChildren;

    /// <summary>
    ///     Gets the identifiers of the row.
    /// </summary>
    public IReadOnlyList<IdentifierRow> Identifiers { get; }

    /// <summary>
    ///     Gets the identifier, or <see langword="null" /> for a row with several ones.
    /// </summary>
    public IdentifierRow? Identifier { get; }

    /// <summary>
    ///     Gets the rows of the identifiers.
    /// </summary>
    public IReadOnlyList<IdentifierNode> Children => field ??= _hasChildren ? [..Identifiers.Select(identifier => new IdentifierNode(this, identifier))] : [];
}
