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
///     Represents a control that draws a unit vector between the axes of the model.
/// </summary>
internal sealed class DirectionDrawing : PictureDrawing
{
    private const double Padding = 8;
    private const double LabelDistance = 10;
    private const double AxisThickness = 1;

    /// <summary>
    ///     The length of an axis in relation to the vector.
    /// </summary>
    /// <remarks>The projection of a unit vector has a length of up to 1.22, and the labels of the axes are farther than its end.</remarks>
    private const double AxisLength = 1.25;

    private static readonly (string Name, Vector3D Direction)[] Axes =
    [
        ("X", new Vector3D(1, 0, 0)),
        ("Y", new Vector3D(0, 1, 0)),
        ("Z", new Vector3D(0, 0, 1))
    ];

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        if (Picture is not DirectionPicture picture)
        {
            return;
        }

        // Only the vertical axis has a label above it
        var labelHeight = LabelDistance + LabelHeight / 2;
        var radius = Math.Max(Bounds.Height - 2 * Padding - labelHeight, 0) / 2;
        var projection = new ShapeProjection(radius / AxisLength, new Point(Bounds.Width / 2, Padding + labelHeight + radius));
        var vector = new Vector3D(picture.X, picture.Y, picture.Z);
        var origin = projection.Origin;

        foreach (var (name, direction) in Axes)
        {
            DrawAxis(context, origin, projection.Project(direction * AxisLength).ToPoint(), CreateLabel(name));
        }

        var end = projection.Project(vector);

        if (Point.Distance(origin, end.ToPoint()) >= ArrowExtensions.GetHeadLength(ArrowExtensions.VectorThickness))
        {
            DrawCoordinates(context, projection, vector);
            context.DrawEllipse(AccentBrush, pen: null, origin, ArrowExtensions.OriginRadius, ArrowExtensions.OriginRadius);
        }

        context.DrawArrow(AccentBrush, origin, end.ToPoint(), ArrowExtensions.VectorThickness, end.Z > 0);
    }

    private void DrawAxis(DrawingContext context, Point origin, Point end, FormattedText label)
    {
        context.DrawArrow(LabelBrush, origin, end, AxisThickness, isTowardViewer: false);

        var direction = (end - origin) / Math.Max(Point.Distance(origin, end), 1);
        context.DrawText(label, end + direction * LabelDistance - new Point(label.Width / 2, label.Height / 2));
    }

    // The projection to the horizontal plane shows the height of the vector
    private void DrawCoordinates(DrawingContext context, ShapeProjection projection, Vector3D vector)
    {
        var foot = projection.Project(new Vector3D(vector.X, vector.Y, 0)).ToPoint();
        var pen = new Pen(AccentBrush, AxisThickness);

        foreach (var dash in new[] { projection.Origin, foot, projection.Project(vector).ToPoint() }.Dash())
        {
            context.DrawGeometry(brush: null, pen, new PolylineGeometry(dash, isFilled: false));
        }
    }
}
