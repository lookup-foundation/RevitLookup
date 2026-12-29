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
using LookupFoundation.UI.Avalonia.Inspection;
using RevitLookup.Contracts.Geometry;
using RevitLookup.Contracts.Inspection.Previews;

namespace RevitLookup.Desktop.Geometry;

/// <summary>
///     Contains extension members for <see cref="ShapePreview" /> to draw it in the window.
/// </summary>
internal static class ShapePreviewExtensions
{
    /// <summary>
    ///     The length of an axis of a point with its arrow in relation to its length without the arrow.
    /// </summary>
    /// <remarks>The add-in draws an axis with a length up to one foot with the same relation.</remarks>
    private const double AxisLengthRatio = 1.8;

    /// <summary>
    ///     Defines extensions for <see cref="ShapePreview" />.
    /// </summary>
    /// <param name="preview">The data of a descriptor.</param>
    extension(ShapePreview preview)
    {
        /// <summary>
        ///     Creates the geometry of the picture.
        /// </summary>
        /// <param name="style">The look with the sizes, or <see langword="null" /> for a picture that doesn't depend on them.</param>
        /// <returns>The geometry in millimeters, or <see langword="null" /> if the data contains nothing to draw.</returns>
        public Geometry3D? CreateGeometry(ShapeStyle? style = null)
        {
            var points = preview.Points.Select(static point => new Vector3D(point.XMillimeters, point.YMillimeters, point.ZMillimeters)).ToArray();
            var lines = preview.Lines.Select(line => line.Select(index => points[index]).ToArray()).ToArray();
            var triangles = preview.Triangles;

            return preview.ShapeKind switch
            {
                ShapeKind.BoundingBox when points is [var minimum, var maximum] => new BoxGeometry3D(minimum, maximum),
                ShapeKind.Solid when triangles.Count > 0 || lines.Length > 0 => new SolidGeometry3D(points, triangles, lines) { Scale = (style?.ScalePercent ?? 100) / 100d },
                ShapeKind.Face or ShapeKind.Mesh when triangles.Count > 0 => new MeshGeometry3D(points, triangles) { Extrusion = style?.ExtrusionMillimeters ?? 0 },
                // The data of a surface with too many triangles contains only the edges of the box around it
                ShapeKind.Face or ShapeKind.Mesh when lines.Length > 0 => new SolidGeometry3D([], [], lines),
                ShapeKind.Curve or ShapeKind.CurveLoop when lines.Length > 0 => new CurveGeometry3D(lines) { Diameter = style?.DiameterMillimeters },
                ShapeKind.Point when points.Length > 0 => new PointGeometry3D { AxisLength = AxisLengthRatio * (style?.AxisLengthMillimeters ?? 1) },
                _ => null
            };
        }
    }
}
