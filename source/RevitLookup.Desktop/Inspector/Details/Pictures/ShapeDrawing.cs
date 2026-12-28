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
using RevitLookup.Contracts.Geometry;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents a control that draws a geometry with the colors that Revit uses for it.
/// </summary>
internal sealed partial class ShapeDrawing : PictureDrawing
{
    private const double Padding = 20;
    private const double LabelBottomPadding = 8;
    private const double LineThickness = 2;
    private const double MeshLineThickness = 1;

    /// <summary>
    ///     The thickness of a tube, which is visible on both sides of its line.
    /// </summary>
    private const double TubeThickness = 3 * LineThickness;

    private const double ArrowHeadSize = 5;

    /// <summary>
    ///     The length of the shortest arrow that the drawing contains if a longer one exists.
    /// </summary>
    /// <remarks>An arrow of a curve has 0.15 of the length of its segment. The head of the shortest arrow covers a half of the segment.</remarks>
    private const double MinArrowLength = 4 * ArrowHeadSize * 0.15;

    static ShapeDrawing()
    {
        AffectsRender<ShapeDrawing>(ShapeStyleProperty);
    }

    /// <summary>
    ///     Gets or sets the colors, the visible parts, and the transparency.
    /// </summary>
    [GeneratedStyledProperty]
    public partial ShapeStyle? ShapeStyle { get; set; }

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        if (Picture is not ShapePicture shape || ShapeStyle is not { } style)
        {
            return;
        }

        var transform = CreateTransform(shape);

        foreach (var element in shape.Elements)
        {
            if (FindBrush(style, element) is { } brush)
            {
                Draw(context, element, brush, 1 - style.TransparencyPercent / 100.0, transform);
            }
        }

        if (shape.Caption.Length > 0)
        {
            var label = CreateLabel(shape.Caption);
            label.MaxTextWidth = Math.Max(Bounds.Width - 2 * LabelBottomPadding, 1);
            label.MaxLineCount = 1;
            label.Trimming = TextTrimming.CharacterEllipsis;
            context.DrawText(label, new Point((Bounds.Width - label.Width) / 2, Bounds.Height - label.Height - LabelBottomPadding));
        }
    }

    private Matrix CreateTransform(ShapePicture shape)
    {
        var points = shape.Elements.SelectMany(GetPoints).Select(Project).ToArray();
        var topLeft = new Point(points.Min(static point => point.X), points.Min(static point => point.Y));
        var bottomRight = new Point(points.Max(static point => point.X), points.Max(static point => point.Y));
        var bounds = new Rect(topLeft, bottomRight);

        var labelHeight = shape.Caption.Length > 0 ? LabelHeight : 0;
        var area = new Rect(Padding, Padding, Math.Max(Bounds.Width - 2 * Padding, 0), Math.Max(Bounds.Height - 2 * Padding - labelHeight, 0));
        var scale = Math.Min(GetScale(area.Width, bounds.Width), GetScale(area.Height, bounds.Height));

        return Matrix.CreateTranslation(-bounds.Center) * Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(area.Center);

        static double GetScale(double available, double size) => size > 0 ? available / size : double.MaxValue;
    }

    private static IEnumerable<Vector3D> GetPoints(ShapeElement element)
    {
        return element switch
        {
            ShapeSurface surface => surface.Polygons.SelectMany(static polygon => polygon),
            ShapeTube tube => tube.Points,
            ShapeLines lines => lines.Lines.SelectMany(static line => line),
            ShapeArrows arrows => arrows.Arrows.SelectMany(static arrow => new[] { arrow.Start, arrow.End })
        };
    }

    private static ISolidColorBrush? FindBrush(ShapeStyle style, ShapeElement element)
    {
        // A plane of a point is visible together with its axis
        var isVisible = FindPart(element.Part) is not { IsVisible: false } && FindPart(element.ColorPart) is not { IsVisible: false };

        return isVisible && Color.TryParse(FindPart(element.ColorPart)?.Color ?? style.Color, out var color) ? new SolidColorBrush(color) : null;

        ShapePartStyle? FindPart(ShapePart part) => style.Parts?.FirstOrDefault(item => item.Part == part);
    }

    private static void Draw(DrawingContext context, ShapeElement element, IBrush brush, double opacity, Matrix transform)
    {
        switch (element)
        {
            case ShapeSurface surface:
                using (context.PushOpacity(opacity))
                {
                    context.DrawGeometry(brush, pen: null, CreateGeometry(surface.Polygons, isClosed: true, transform));
                }

                break;
            case ShapeTube tube:
                using (context.PushOpacity(opacity))
                {
                    context.DrawGeometry(brush: null, new Pen(brush, TubeThickness, lineJoin: PenLineJoin.Round), CreateGeometry([tube.Points], isClosed: false, transform));
                }

                break;
            case ShapeLines lines:
                context.DrawGeometry(brush: null, new Pen(brush, lines.Part is ShapePart.Mesh ? MeshLineThickness : LineThickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round), CreateGeometry(lines.Lines, isClosed: false, transform));
                break;
            case ShapeArrows arrows:
                DrawArrows(context, arrows.Arrows.Select(arrow => (Project(arrow.Start).Transform(transform), Project(arrow.End).Transform(transform))).ToArray(), brush);
                break;
        }
    }

    // A curve with many short segments has one arrow
    private static void DrawArrows(DrawingContext context, IReadOnlyList<(Point Start, Point End)> arrows, IBrush brush)
    {
        var pen = new Pen(brush, LineThickness, lineCap: PenLineCap.Round);
        var visibleArrows = arrows.Where(static arrow => GetLength(arrow) >= MinArrowLength).DefaultIfEmpty(arrows.MaxBy(GetLength)).Where(static arrow => GetLength(arrow) > 0);

        foreach (var (start, end) in visibleArrows)
        {
            context.DrawLine(pen, start, end);
            context.DrawGeometry(brush, pen: null, CreateArrowHead(start, end));
        }

        static double GetLength((Point Start, Point End) arrow) => Point.Distance(arrow.Start, arrow.End);
    }

    private static PolylineGeometry CreateArrowHead(Point start, Point end)
    {
        var direction = (end - start) / Point.Distance(start, end);
        var side = new Point(-direction.Y, direction.X);

        return new PolylineGeometry([end + direction * ArrowHeadSize, end - direction * ArrowHeadSize + side * ArrowHeadSize, end - direction * ArrowHeadSize - side * ArrowHeadSize], isFilled: true);
    }

    private static StreamGeometry CreateGeometry(IEnumerable<Vector3D[]> figures, bool isClosed, Matrix transform)
    {
        var geometry = new StreamGeometry();
        using var context = geometry.Open();
        context.SetFillRule(FillRule.NonZero);

        foreach (var figure in figures)
        {
            context.BeginFigure(Project(figure[0]).Transform(transform), isClosed);

            foreach (var point in figure.Skip(1))
            {
                context.LineTo(Project(point).Transform(transform));
            }

            context.EndFigure(isClosed);
        }

        return geometry;
    }

    private static Point Project(Vector3D point)
    {
        return Project(point.X, point.Y, point.Z);
    }
}
