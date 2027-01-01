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
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection.Values;
using RevitLookup.Contracts.Serialization;

namespace RevitLookup.Contracts.Inspection.Previews;

/// <summary>
///     Represents the data of a drawing.
/// </summary>
[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind", TypeClassifier = typeof(UnknownKindClassifier<ObjectPreview, UnknownPreview>))]
[JsonDerivedType(typeof(CompoundStructurePreview), "compoundStructure")]
[JsonDerivedType(typeof(RoomBoundaryPreview), "roomBoundary")]
[JsonDerivedType(typeof(ShapePreview), "shape")]
[JsonDerivedType(typeof(SheetPreview), "sheet")]
[JsonDerivedType(typeof(ColorPreview), "color")]
[JsonDerivedType(typeof(ImagePreview), "image")]
[JsonDerivedType(typeof(UnknownPreview), "unknown")]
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

    /// <summary>
    ///     Gets or initializes the thickness of all layers in the units of the request.
    /// </summary>
    public required QuantityValue Width { get; init; }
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
    ///     Gets or initializes the document and the ID of the material, or <see langword="null" /> if the layer has no material.
    /// </summary>
    public ElementReference? MaterialElement { get; init; }

    /// <summary>
    ///     Gets or initializes the color of the material in the form <c>#RRGGBB</c>, or <see langword="null" /> if the layer has no material.
    /// </summary>
    public string? Color { get; init; }

    /// <summary>
    ///     Gets or initializes the thickness of the layer in the drawing.
    /// </summary>
    public required double WidthMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the thickness of the layer in the units of the request.
    /// </summary>
    public required QuantityValue Width { get; init; }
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

    /// <summary>
    ///     Gets or initializes the area of the room in the units of the request.
    /// </summary>
    public required QuantityValue Area { get; init; }
}

/// <summary>
///     Represents a closed loop of a boundary.
/// </summary>
public sealed record BoundaryLoop
{
    /// <summary>
    ///     Gets or initializes the segments. Each one starts at the end of the previous segment.
    /// </summary>
    public required IReadOnlyList<BoundarySegment> Segments { get; init; }
}

/// <summary>
///     Represents a line or a curve that one wall, one column, or one separation line forms.
/// </summary>
public sealed record BoundarySegment
{
    /// <summary>
    ///     Gets or initializes the points from the start to the end. A line has two points, and a curve has more.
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

/// <summary>
///     Represents the geometry that Revit can draw in its views.
/// </summary>
/// <remarks>A <see cref="DrawnShape" /> with the same document and the same path is the shape of this object.</remarks>
public sealed record ShapePreview : ObjectPreview
{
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
    ///     Gets or initializes the points of the geometry.
    /// </summary>
    /// <remarks>For a box, the list contains the corners with the smallest and the largest coordinates.</remarks>
    public required IReadOnlyList<ShapePoint> Points { get; init; }

    /// <summary>
    ///     Gets or initializes the triangles of the surface.
    /// </summary>
    /// <remarks>Each three items are the positions of the corners in <see cref="Points" />.</remarks>
    public IReadOnlyList<int> Triangles { get; init; } = [];

    /// <summary>
    ///     Gets or initializes the lines of a curve or of the edges.
    /// </summary>
    /// <remarks>Each line contains the positions of its points in <see cref="Points" />.</remarks>
    public IReadOnlyList<IReadOnlyList<int>> Lines { get; init; } = [];

    /// <summary>
    ///     Gets or initializes the lengths of a box along the three axes in the units of the request, or <see langword="null" /> for another geometry.
    /// </summary>
    public IReadOnlyList<QuantityValue>? Size { get; init; }
}

/// <summary>
///     Represents a point in the model.
/// </summary>
public sealed record ShapePoint
{
    /// <summary>
    ///     Gets or initializes the first coordinate.
    /// </summary>
    public required double XMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the second coordinate.
    /// </summary>
    public required double YMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the third coordinate.
    /// </summary>
    public required double ZMillimeters { get; init; }
}

/// <summary>
///     Represents a sheet and the views on it.
/// </summary>
public sealed record SheetPreview : ObjectPreview
{
    /// <summary>
    ///     Gets or initializes the width of the sheet in the drawing.
    /// </summary>
    public required double WidthMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the height of the sheet in the drawing.
    /// </summary>
    public required double HeightMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the width of the sheet in the units of the request.
    /// </summary>
    public required QuantityValue Width { get; init; }

    /// <summary>
    ///     Gets or initializes the height of the sheet in the units of the request.
    /// </summary>
    public required QuantityValue Height { get; init; }

    /// <summary>
    ///     Gets or initializes the views on the sheet.
    /// </summary>
    public required IReadOnlyList<SheetViewport> Viewports { get; init; }
}

/// <summary>
///     Represents the place of a view on a sheet.
/// </summary>
public sealed record SheetViewport
{
    /// <summary>
    ///     Gets or initializes the name of the view.
    /// </summary>
    public required string Name { get; init; }

    /// <summary>
    ///     Gets or initializes the distance between the left edge of the sheet and the left edge of the view.
    /// </summary>
    public required double XMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the distance between the lower edge of the sheet and the lower edge of the view.
    /// </summary>
    public required double YMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the width of the view.
    /// </summary>
    public required double WidthMillimeters { get; init; }

    /// <summary>
    ///     Gets or initializes the height of the view.
    /// </summary>
    public required double HeightMillimeters { get; init; }
}

/// <summary>
///     Represents the color of a material.
/// </summary>
public sealed record ColorPreview : ObjectPreview
{
    /// <summary>
    ///     Gets or initializes the color in the form <c>#RRGGBB</c>.
    /// </summary>
    public required string Color { get; init; }
}

/// <summary>
///     Represents the pixels of an image.
/// </summary>
/// <remarks>An image that exceeds the size of the request has fewer pixels and the same proportions.</remarks>
public sealed record ImagePreview : ObjectPreview
{
    /// <summary>
    ///     Gets or initializes the type of <see cref="Content" />, for example <c>image/png</c>.
    /// </summary>
    public required string MediaType { get; init; }

    /// <summary>
    ///     Gets or initializes the bytes of the file. Their JSON is a text in the encoding Base64.
    /// </summary>
    public required byte[] Content { get; init; }
}

/// <summary>
///     Represents a drawing of a kind that this version of RevitLookup doesn't know.
/// </summary>
public sealed record UnknownPreview : ObjectPreview;
