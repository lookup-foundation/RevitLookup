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
internal sealed class DirectionDrawing : AxesDrawing
{
    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        if (Picture is not DirectionPicture picture)
        {
            return;
        }

        var axes = CreateProjection(Bounds.Size);
        var origin = axes.Origin;

        foreach (var (name, direction) in Axes)
        {
            var label = CreateLabel(name);
            context.DrawArrow(LabelBrush, origin, axes.Project(direction).ToPoint(), AxisThickness, isTowardViewer: false);
            context.DrawText(label, GetLabelCenter(axes, direction) - new Point(label.Width / 2, label.Height / 2));
        }

        var projection = axes with { Scale = axes.Scale / AxisLength };
        var vector = new Vector3D(picture.X, picture.Y, picture.Z);
        var end = projection.Project(vector);

        if (Point.Distance(origin, end.ToPoint()) >= ArrowExtensions.GetHeadLength(ArrowExtensions.VectorThickness))
        {
            // The projection to the horizontal plane shows the height of the vector
            DrawDashes(context, origin, projection.Project(new Vector3D(vector.X, vector.Y, 0)).ToPoint(), end.ToPoint());
            context.DrawEllipse(AccentBrush, pen: null, origin, ArrowExtensions.OriginRadius, ArrowExtensions.OriginRadius);
        }

        context.DrawArrow(AccentBrush, origin, end.ToPoint(), ArrowExtensions.VectorThickness, end.Z > 0);
    }
}
