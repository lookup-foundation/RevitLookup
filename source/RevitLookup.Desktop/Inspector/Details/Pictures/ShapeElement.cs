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

using Avalonia;
using RevitLookup.Contracts.Geometry;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents figures of one part of a <see cref="ShapePicture" /> in the space of the model.
/// </summary>
/// <param name="Part">The part that determines the visibility.</param>
/// <param name="ColorPart">The part that determines the color.</param>
internal closed record ShapeElement(ShapePart Part, ShapePart ColorPart);

/// <summary>
///     Represents surfaces with the transparency of the shape.
/// </summary>
/// <param name="Part">The part that determines the visibility.</param>
/// <param name="ColorPart">The part that determines the color.</param>
/// <param name="Polygons">The corners of each surface.</param>
internal sealed record ShapeSurface(ShapePart Part, ShapePart ColorPart, IReadOnlyList<Vector3D[]> Polygons) : ShapeElement(Part, ColorPart);

/// <summary>
///     Represents a tube around a line with the transparency of the shape.
/// </summary>
/// <param name="Points">The points of the line.</param>
internal sealed record ShapeTube(Vector3D[] Points) : ShapeElement(ShapePart.Surface, ShapePart.Surface);

/// <summary>
///     Represents lines.
/// </summary>
/// <param name="Part">The part that determines the visibility and the color.</param>
/// <param name="Lines">The points of each line.</param>
internal sealed record ShapeLines(ShapePart Part, IReadOnlyList<Vector3D[]> Lines) : ShapeElement(Part, Part);

/// <summary>
///     Represents arrows.
/// </summary>
/// <param name="Part">The part that determines the visibility and the color.</param>
/// <param name="Arrows">The start and the end of each arrow.</param>
internal sealed record ShapeArrows(ShapePart Part, IReadOnlyList<(Vector3D Start, Vector3D End)> Arrows) : ShapeElement(Part, Part);
