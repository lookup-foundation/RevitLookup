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

namespace RevitLookup.Contracts.Sessions;

/// <summary>
///     Represents a request of a person in Revit to show the window.
/// </summary>
public sealed record WindowRequest
{
    /// <summary>
    ///     Gets or initializes the identifier of the document that was active when the person started the command, or <see langword="null" /> if no document was active.
    /// </summary>
    /// <remarks>An object of the request can belong to another document, for example to a linked one.</remarks>
    public string? DocumentId { get; init; }

    /// <summary>
    ///     Gets or initializes the identifiers of the objects that the window opens.
    /// </summary>
    /// <value>An empty list requests the window of the document with its last content.</value>
    public required IReadOnlyList<string> ObjectIds { get; init; }
}
