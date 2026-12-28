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
///     Represents the place of an element in Revit.
/// </summary>
public sealed record ElementReference
{
    /// <summary>
    ///     Gets or initializes the identifier of the document that contains the element.
    /// </summary>
    public required string DocumentId { get; init; }

    /// <summary>
    ///     Gets or initializes the ID of the element in the document.
    /// </summary>
    public required long ElementId { get; init; }
}
