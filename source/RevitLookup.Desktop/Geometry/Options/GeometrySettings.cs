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

namespace RevitLookup.Desktop.Geometry.Options;

/// <summary>
///     Represents the looks of the shapes in the views of Revit.
/// </summary>
internal sealed record GeometrySettings
{
    /// <summary>
    ///     The name of the file with these settings.
    /// </summary>
    public const string FileName = "Geometry.json";

    /// <summary>
    ///     Gets or initializes the look of a bounding box.
    /// </summary>
    public ShapeSettings BoundingBox { get; init; } = new();

    /// <summary>
    ///     Gets or initializes the look of a face.
    /// </summary>
    public ShapeSettings Face { get; init; } = new();

    /// <summary>
    ///     Gets or initializes the look of a mesh.
    /// </summary>
    public ShapeSettings Mesh { get; init; } = new();

    /// <summary>
    ///     Gets or initializes the look of a solid.
    /// </summary>
    public ShapeSettings Solid { get; init; } = new();

    /// <summary>
    ///     Gets or initializes the look of a curve or an edge.
    /// </summary>
    public ShapeSettings Curve { get; init; } = new();

    /// <summary>
    ///     Gets or initializes the look of a chain of curves.
    /// </summary>
    public ShapeSettings CurveLoop { get; init; } = new();

    /// <summary>
    ///     Gets or initializes the look of a point.
    /// </summary>
    public ShapeSettings Point { get; init; } = new();
}
