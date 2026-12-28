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
///     Represents a surface with the transparency of the shape.
/// </summary>
/// <param name="Part">The part that determines the visibility.</param>
/// <param name="ColorPart">The part that determines the color.</param>
/// <param name="Corners">The corners of the triangles, three for each one.</param>
internal sealed record ShapeSurface(ShapePart Part, ShapePart ColorPart, Vector3D[] Corners) : ShapeElement(Part, ColorPart);

/// <summary>
///     Represents a tube around lines with the transparency of the shape.
/// </summary>
/// <param name="Lines">The points of each line.</param>
/// <param name="Diameter">The diameter in the space of the model, or <see langword="null" /> for a tube with a constant thickness in the drawing.</param>
internal sealed record ShapeTube(IReadOnlyList<Vector3D[]> Lines, double? Diameter = null) : ShapeElement(ShapePart.Surface, ShapePart.Surface);

/// <summary>
///     Represents the edges of a surface.
/// </summary>
/// <param name="Part">The part that determines the visibility and the color.</param>
/// <param name="Lines">The points of each edge.</param>
internal sealed record ShapeEdges(ShapePart Part, IReadOnlyList<Vector3D[]> Lines) : ShapeElement(Part, Part);

/// <summary>
///     Represents the sides of the triangles of a surface.
/// </summary>
/// <param name="Corners">The corners of the triangles, three for each one.</param>
internal sealed record ShapeTriangles(Vector3D[] Corners) : ShapeElement(ShapePart.Mesh, ShapePart.Mesh);

/// <summary>
///     Represents lines that no surface covers.
/// </summary>
/// <param name="Lines">The points of each line.</param>
internal sealed record ShapeCurves(IReadOnlyList<Vector3D[]> Lines) : ShapeElement(ShapePart.Curve, ShapePart.Curve);

/// <summary>
///     Represents the direction of lines.
/// </summary>
/// <param name="Lines">The points of each line from its start to its end.</param>
internal sealed record ShapeDirections(IReadOnlyList<Vector3D[]> Lines) : ShapeElement(ShapePart.Direction, ShapePart.Direction);

/// <summary>
///     Represents a normal of a surface.
/// </summary>
/// <param name="Origin">The start of the normal.</param>
/// <param name="Direction">The unit vector of the normal.</param>
internal sealed record ShapeNormal(Vector3D Origin, Vector3D Direction) : ShapeElement(ShapePart.Normals, ShapePart.Normals);

/// <summary>
///     Represents the directions of the three axes at a corner of a box.
/// </summary>
/// <param name="Corner">The corner.</param>
/// <param name="Sign">1 for the directions of the axes, or -1 for the opposite ones.</param>
internal sealed record ShapeCornerAxes(Vector3D Corner, int Sign) : ShapeElement(ShapePart.Axes, ShapePart.Axes);

/// <summary>
///     Represents an axis through a point.
/// </summary>
/// <param name="Part">The part that determines the visibility and the color.</param>
/// <param name="End">The end of the axis, whose other end is on the opposite side of the point.</param>
internal sealed record ShapeAxis(ShapePart Part, Vector3D End) : ShapeElement(Part, Part);
