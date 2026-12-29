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
using Avalonia.Media;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents a control that draws a value between the axes of the model.
/// </summary>
internal abstract class AxesDrawing : PictureDrawing
{
    /// <summary>
    ///     The space between the edge of the drawing and its content.
    /// </summary>
    protected const double Padding = 8;

    /// <summary>
    ///     The length of an axis in relation to a value with the length 1.
    /// </summary>
    /// <remarks>The projection of a unit vector has a length of up to 1.22, and the labels of the axes are farther than its end.</remarks>
    protected const double AxisLength = 1.25;

    /// <summary>
    ///     The distance from the end of an axis to the center of its name.
    /// </summary>
    protected const double LabelDistance = 10;

    /// <summary>
    ///     The thickness of an axis and of a dashed line.
    /// </summary>
    protected const double AxisThickness = 1;

    /// <summary>
    ///     The names and the directions of the axes.
    /// </summary>
    protected static readonly IReadOnlyList<(string Name, Vector3D Direction)> Axes =
    [
        ("X", new Vector3D(1, 0, 0)),
        ("Y", new Vector3D(0, 1, 0)),
        ("Z", new Vector3D(0, 0, 1))
    ];

    /// <summary>
    ///     Creates the projection whose vertical axis fills the height of the drawing.
    /// </summary>
    /// <param name="size">The size of the drawing.</param>
    /// <returns>The projection. An axis of the model with the length 1 ends below its label.</returns>
    protected static ShapeProjection CreateProjection(Size size)
    {
        // Only the vertical axis has a label above it
        var labelHeight = LabelDistance + LabelHeight / 2;
        var length = Math.Max(size.Height - 2 * Padding - labelHeight, 0) / 2;

        return new ShapeProjection(length, new Point(size.Width / 2, Padding + labelHeight + length));
    }

    /// <summary>
    ///     Finds the center of the name of an axis.
    /// </summary>
    /// <param name="projection">The projection.</param>
    /// <param name="direction">The direction of the axis.</param>
    /// <returns>The place behind the end of the axis.</returns>
    protected static Point GetLabelCenter(ShapeProjection projection, Vector3D direction)
    {
        return (projection with { Scale = projection.Scale + LabelDistance }).Project(direction).ToPoint();
    }

    /// <summary>
    ///     Draws a dashed line of the value.
    /// </summary>
    /// <param name="context">The context of the drawing.</param>
    /// <param name="line">The points of the line.</param>
    protected void DrawDashes(DrawingContext context, params IReadOnlyList<Point> line)
    {
        var pen = new Pen(AccentBrush, AxisThickness);

        foreach (var dash in line.Dash())
        {
            context.DrawGeometry(brush: null, pen, new PolylineGeometry(dash, isFilled: false));
        }
    }
}
