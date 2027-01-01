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
///     Represents a shape in the views of Revit.
/// </summary>
public sealed record DrawnShape
{
    /// <summary>
    ///     Gets or initializes the identifier of the shape.
    /// </summary>
    public required string ShapeId { get; init; }

    /// <summary>
    ///     Gets or initializes the identifier of the object that has this geometry.
    /// </summary>
    /// <remarks>A request that draws the shape with another style accepts the identifier also after the release of the object.</remarks>
    public required string ObjectId { get; init; }

    /// <summary>
    ///     Gets or initializes the kind of the geometry.
    /// </summary>
    public required ShapeKind ShapeKind { get; init; }

    /// <summary>
    ///     Gets or initializes the identifier of the document of the object.
    /// </summary>
    public required string DocumentId { get; init; }

    /// <summary>
    ///     Gets or initializes the path that opens the object.
    /// </summary>
    public required string Path { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the object.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the message of the failure that hid the shape, or <see langword="null" /> if the shape is visible.
    /// </summary>
    public string? ErrorMessage { get; init; }
}
