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

using RevitLookup.Playground.Model.Elements;

namespace RevitLookup.Playground.Sessions;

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
    ///     Gets or initializes the changed elements.
    /// </summary>
    public IReadOnlyCollection<SampleElement> ModifiedElements { get; init; } = [];

    /// <summary>
    ///     Gets or initializes the deleted elements.
    /// </summary>
    public IReadOnlyCollection<SampleElement> DeletedElements { get; init; } = [];

    /// <summary>
    ///     Gets or initializes the elements that Revit returned to the document after an undo.
    /// </summary>
    public IReadOnlyCollection<SampleElement> RestoredElements { get; init; } = [];

    /// <summary>
    ///     Gets or initializes the method of the add-in that changed the document, or <see langword="null" /> for a command of Revit.
    /// </summary>
    public string? CalledFrom { get; init; }
}
