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

namespace RevitLookup.Descriptors.Previews;

/// <summary>
///     Represents the object of Revit that a picture shows.
/// </summary>
internal closed record PreviewSource;

/// <summary>
///     Represents the layers of a wall, a floor, a roof, or a ceiling.
/// </summary>
/// <param name="Structure">The structure that contains the layers.</param>
internal sealed record CompoundStructureSource(CompoundStructure Structure) : PreviewSource;

/// <summary>
///     Represents the boundary of a room, an area, or a space.
/// </summary>
/// <param name="Element">The room, the area, or the space.</param>
internal sealed record BoundarySource(SpatialElement Element) : PreviewSource;

/// <summary>
///     Represents the frame of a sheet and the views on it.
/// </summary>
/// <param name="Sheet">The sheet.</param>
internal sealed record SheetSource(ViewSheet Sheet) : PreviewSource;

/// <summary>
///     Represents the color of a material.
/// </summary>
/// <param name="Color">The color.</param>
internal sealed record ColorSource(Color Color) : PreviewSource;

/// <summary>
///     Represents the pixels of an image.
/// </summary>
/// <param name="Image">The image of WPF or of <c>System.Drawing</c>.</param>
internal sealed record ImageSource(object Image) : PreviewSource;

/// <summary>
///     Represents the dimensions of an element.
/// </summary>
/// <param name="Box">The box around the element in the model.</param>
internal sealed record DimensionsSource(BoundingBoxXYZ Box) : PreviewSource;

/// <summary>
///     Represents a shape that Revit can draw in its views.
/// </summary>
/// <param name="Shape">The curve, the curve loop, the edge, the face, the solid, the mesh, the box, or the vector.</param>
internal sealed record ShapeSource(object Shape) : PreviewSource
{
    /// <summary>
    ///     The length in feet or the area in square feet above which a curve, an edge, or a face has a picture.
    /// </summary>
    public const double MinimumSize = 1e-6;
}
