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
    private const double Padding = 20;
    private const double LabelDistance = 10;
    private const double AxisOpacity = 0.25;
    private const double VectorThickness = 3;
    private const double ArrowSize = 6;
    private const double OriginRadius = 4;

    private static readonly (string Name, Point End)[] Axes =
    [
        ("X", Project(1, 0, 0)),
        ("Y", Project(0, 1, 0)),
        ("Z", Project(0, 0, 1))
    ];

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        if (Picture is not DirectionPicture direction)
        {
            return;
        }

        var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
        var radius = Bounds.Height / 2 - Padding;

        foreach (var (name, end) in Axes)
        {
            DrawAxis(context, center, end, radius, CreateLabel(name));
        }

        var tip = center + Project(direction.X, direction.Y, direction.Z) * radius;
        context.DrawLine(new Pen(AccentBrush, VectorThickness, lineCap: PenLineCap.Round), center, tip);
        context.DrawEllipse(AccentBrush, pen: null, center, OriginRadius, OriginRadius);
        DrawArrow(context, center, tip);
    }

    private void DrawAxis(DrawingContext context, Point center, Point end, double radius, FormattedText label)
    {
        using (context.PushOpacity(AxisOpacity))
        {
            context.DrawLine(new Pen(LineBrush), center - end * radius, center + end * radius);
        }

        context.DrawText(label, center + end * (radius + LabelDistance) - new Point(label.Width / 2, label.Height / 2));
    }

    // A vector that points at the viewer has no length in the drawing
    private void DrawArrow(DrawingContext context, Point center, Point tip)
    {
        var length = Point.Distance(center, tip);
        if (length < ArrowSize)
        {
            return;
        }

        var forward = (tip - center) / length * ArrowSize;
        var side = new Point(-forward.Y, forward.X);
        context.DrawGeometry(AccentBrush, pen: null, new PolylineGeometry([tip + forward, tip - forward + side, tip - forward - side], isFilled: true));
    }
}
