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

using System.Globalization;
using Avalonia;
using Avalonia.Media;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents a control that draws the boundary of a room and its area.
/// </summary>
internal sealed class BoundaryDrawing : PictureDrawing
{
    private const double Padding = 20;
    private const double LabelBottomPadding = 8;
    private const double FillOpacity = 0.5;
    private const double LineThickness = 2;

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        if (Picture is not BoundaryPicture boundary)
        {
            return;
        }

        var loops = boundary.Loops.Select(loop => loop.Points.Select(point => Project(point.XMillimeters, point.YMillimeters, z: 0)).ToArray()).ToArray();
        var geometry = CreateGeometry(loops, CreateTransform(loops));

        using (context.PushOpacity(FillOpacity))
        {
            context.DrawGeometry(AccentBrush, pen: null, geometry);
        }

        context.DrawGeometry(brush: null, new Pen(AccentBrush, LineThickness, lineJoin: PenLineJoin.Round), geometry);

        var label = CreateLabel(string.Create(CultureInfo.InvariantCulture, $"{boundary.SquareMeters:0.##} m²"));
        context.DrawText(label, new Point((Bounds.Width - label.Width) / 2, Bounds.Height - label.Height - LabelBottomPadding));
    }

    private Matrix CreateTransform(IReadOnlyList<Point[]> loops)
    {
        var points = loops.SelectMany(loop => loop).ToArray();
        var topLeft = new Point(points.Min(point => point.X), points.Min(point => point.Y));
        var bottomRight = new Point(points.Max(point => point.X), points.Max(point => point.Y));
        var bounds = new Rect(topLeft, bottomRight);

        var area = new Rect(Padding, Padding, Math.Max(Bounds.Width - 2 * Padding, 0), Math.Max(Bounds.Height - 2 * Padding - LabelHeight, 0));
        var scale = Math.Min(area.Width / Math.Max(bounds.Width, 1), area.Height / Math.Max(bounds.Height, 1));

        return Matrix.CreateTranslation(-bounds.Center) * Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(area.Center);
    }

    private static StreamGeometry CreateGeometry(IEnumerable<Point[]> loops, Matrix transform)
    {
        var geometry = new StreamGeometry();
        using var context = geometry.Open();
        context.SetFillRule(FillRule.EvenOdd);

        foreach (var loop in loops)
        {
            context.BeginFigure(loop[0].Transform(transform));

            foreach (var point in loop.Skip(1))
            {
                context.LineTo(point.Transform(transform));
            }

            context.EndFigure(isClosed: true);
        }

        return geometry;
    }
}
