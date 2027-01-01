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

namespace RevitLookup.Contracts.Inspection;

/// <summary>
///     Represents a request for the object at a path.
/// </summary>
public sealed record OpenObjectRequest
{
    /// <summary>
    ///     Gets or initializes the path, for example <c>850211.WallType</c>.
    /// </summary>
    /// <remarks>The path <c>Selection</c> opens the list of the objects that a person selected in the document.</remarks>
    public required string Path { get; init; }

    /// <summary>
    ///     Gets or initializes the identifier of the document, or <see langword="null" /> for the active document.
    /// </summary>
    /// <remarks>With the identifier of a linked document, the path starts in this document or with the ID of its link.</remarks>
    public string? DocumentId { get; init; }

    /// <summary>
    ///     Gets or initializes the units of the quantities.
    /// </summary>
    /// <value>
    ///     Defaults to <see cref="QuantityUnitSystem.Project" />.
    /// </value>
    public QuantityUnitSystem Units { get; init; }
}
