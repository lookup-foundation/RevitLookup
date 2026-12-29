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

namespace RevitLookup.Backend.Inspection.Elements;

/// <summary>
///     Represents the properties that group an element.
/// </summary>
internal sealed record ElementProperties
{
    /// <summary>
    ///     Gets or initializes the ID of the element.
    /// </summary>
    public required long ElementId { get; init; }

    /// <summary>
    ///     Gets or initializes the class of the element in the Revit API.
    /// </summary>
    public required Type Class { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the element is a type of other elements.
    /// </summary>
    public required bool IsType { get; init; }

    /// <summary>
    ///     Gets or initializes the ID of the category, or <see langword="null" /> if the element has none.
    /// </summary>
    public long? CategoryId { get; init; }

    /// <summary>
    ///     Gets or initializes the ID of the level, or <see langword="null" /> if the element belongs to none.
    /// </summary>
    public long? LevelId { get; init; }

    /// <summary>
    ///     Gets or initializes the ID of the type, or <see langword="null" /> if the element has none.
    /// </summary>
    public long? TypeId { get; init; }
}
