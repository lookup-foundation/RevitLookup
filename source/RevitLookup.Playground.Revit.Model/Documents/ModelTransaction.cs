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

using RevitLookup.Playground.Revit.Model.Elements;

namespace RevitLookup.Playground.Revit.Model.Documents;

/// <summary>
///     Represents a committed or an undone change of the document.
/// </summary>
internal sealed record ModelTransaction
{
    /// <summary>
    ///     Gets or initializes the name of the transaction.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the changed document.
    /// </summary>
    public required SampleDocument Document { get; init; }

    /// <summary>
    ///     Gets or initializes the added elements.
    /// </summary>
    public IReadOnlyCollection<SampleElement> AddedElements { get; init; } = [];

    /// <summary>
    ///     Gets or initializes the changed elements.
    /// </summary>
    public IReadOnlyCollection<SampleElement> ModifiedElements { get; init; } = [];

    /// <summary>
    ///     Gets or initializes the deleted elements.
    /// </summary>
    public IReadOnlyCollection<SampleElement> DeletedElements { get; init; } = [];

    /// <summary>
    ///     Gets or initializes the method of the add-in that changed the document, or <see langword="null" /> for a command of Revit.
    /// </summary>
    public string? CalledFrom { get; init; }

    /// <summary>
    ///     Gets or initializes the function that restores the document, or <see langword="null" /> if a person can't undo the change.
    /// </summary>
    public Action? Undo { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether a person undid the change.
    /// </summary>
    public bool IsUndone { get; init; }
}
