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

using System.Text.Json.Serialization;

namespace RevitLookup.Contracts.Inspection.Previews;

/// <summary>
///     Represents the data of a drawing.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(CompoundStructurePreview), "compoundStructure")]
[JsonDerivedType(typeof(RoomBoundaryPreview), "roomBoundary")]
public closed record ObjectPreview;

/// <summary>
///     Represents the layers of a wall, a floor, a roof, or a ceiling.
/// </summary>
public sealed record CompoundStructurePreview : ObjectPreview
{
    /// <summary>
    ///     Gets or initializes the layers from the exterior side to the interior side.
    /// </summary>
    public required IReadOnlyList<CompoundStructureLayer> Layers { get; init; }
}

/// <summary>
///     Represents a layer of a compound structure.
/// </summary>
public sealed record CompoundStructureLayer
{
    /// <summary>
    ///     Gets or initializes the function of the layer, for example <c>Structure</c>.
    /// </summary>
    public required string Function { get; init; }

    /// <summary>
    ///     Gets or initializes the name of the material, or <see langword="null" /> if the category of the object defines the material.
    /// </summary>
    public string? Material { get; init; }

    /// <summary>
    ///     Gets or initializes the color of the material in the form <c>#RRGGBB</c>, or <see langword="null" /> if the layer has no material.
    /// </summary>
    public string? Color { get; init; }

    /// <summary>
    ///     Gets or initializes the thickness of the layer.
    /// </summary>
    public required double WidthMillimeters { get; init; }
}

/// <summary>
///     Represents the boundary of a room.
/// </summary>
public sealed record RoomBoundaryPreview : ObjectPreview
{
    /// <summary>
    ///     Gets or initializes the closed loops of the boundary.
    /// </summary>
    public required IReadOnlyList<BoundaryLoop> Loops { get; init; }
}

/// <summary>
///     Represents a closed loop of a boundary.
/// </summary>
public sealed record BoundaryLoop
{
    /// <summary>
    ///     Gets or initializes the points of the loop in their order.
    /// </summary>
    public required IReadOnlyList<BoundaryPoint> Points { get; init; }
}

/// <summary>
///     Represents a point of a boundary on the plane of the level.
/// </summary>
public sealed record BoundaryPoint
{
    /// <summary>
    ///     Gets or initializes the first coordinate.
    /// </summary>
    public required double XMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the second coordinate.
    /// </summary>
    public required double YMillimeters { get; init; }
}
