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
///     Represents an open document.
/// </summary>
public sealed record OpenDocument
{
    /// <summary>
    ///     Gets or initializes the identifier of the document, which is valid until the document closes.
    /// </summary>
    public required string Id { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the document.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the active view of Revit shows the document.
    /// </summary>
    public required bool IsActive { get; init; }
}
