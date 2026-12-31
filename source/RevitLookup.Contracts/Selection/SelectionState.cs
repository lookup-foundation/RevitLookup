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

namespace RevitLookup.Contracts.Selection;

/// <summary>
///     Represents the selection in an open document of Revit.
/// </summary>
public sealed record SelectionState
{
    /// <summary>
    ///     Gets or initializes the identifier of the document whose window contains the selection.
    /// </summary>
    /// <remarks>An element of a linked document is selected in the document with the link.</remarks>
    public required string DocumentId { get; init; }

    /// <summary>
    ///     Gets or initializes the identifiers of the selected objects.
    /// </summary>
    public required IReadOnlyList<string> ObjectIds { get; init; }
}
