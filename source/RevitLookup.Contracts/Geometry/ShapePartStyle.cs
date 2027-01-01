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

namespace RevitLookup.Contracts.Geometry;

/// <summary>
///     Represents the style of a part of a shape.
/// </summary>
public sealed record ShapePartStyle
{
    /// <summary>
    ///     Gets or initializes the part.
    /// </summary>
    public required ShapePart Part { get; init; }

    /// <summary>
    ///     Gets or initializes the color in the form <c>#RRGGBB</c>, or <see langword="null" /> for the color of the shape.
    /// </summary>
    public string? Color { get; init; }

    /// <summary>
    ///     Gets or initializes a value indicating whether the view contains the part.
    /// </summary>
    public required bool IsVisible { get; init; }
}
