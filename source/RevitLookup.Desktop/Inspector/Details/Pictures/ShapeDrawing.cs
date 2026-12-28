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
using Avalonia.Controls;
using Avalonia.Media;
using RevitLookup.Contracts.Geometry;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents a control that draws a geometry as a shaded model with the colors that a person sets for Revit.
/// </summary>
/// <remarks>
///     ISO 128-2:2022, 5.1: the widths of extra-wide, wide, and narrow lines are in the ratio 4:2:1.
///     ISO 128-24:1999: a visible edge is a continuous wide line, and a hidden edge is a dashed narrow line.
///     Technical illustrations have a bold outline and thin inner lines: https://faculty.cc.gatech.edu/~jarek/graphics/papers/11NPRGooch.pdf
/// </remarks>
internal sealed partial class ShapeDrawing : PictureDrawing
{
    private const double Padding = 20;

    private const double NarrowThickness = 1;
    private const double WideThickness = 2 * NarrowThickness;

    /// <summary>
    ///     The thickness of a curve inside its tube.
    /// </summary>
    private const double CurveThickness = NarrowThickness * ArrowExtensions.WidthRatio;

    /// <summary>
    ///     The thickness of the tube around a curve.
    /// </summary>
    /// <remarks>ISO 128-2:2022, 5.1: 4 is the ratio between an extra-wide and a narrow line.</remarks>
    private const double TubeThickness = 4 * CurveThickness;

    /// <summary>
    ///     The thickness of the sides of the triangles inside a surface.
    /// </summary>
    /// <remarks>These lines are paler than the edges because they cover a half of a pixel.</remarks>
    private const double TriangleThickness = NarrowThickness / 2;

    /// <summary>
    ///     The smallest height of a triangle whose sides are visible inside a surface.
    /// </summary>
    /// <remarks>ISO 128-2:2022, 6.1: the space between parallel lines is at least 0.7 mm, which is 2.65 units of 1/96 inch.</remarks>
    private const double MinTriangleHeight = 0.7 / 25.4 * 96;

    /// <summary>
    ///     The opacity of the planes of a point.
    /// </summary>
    /// <remarks>
    ///     The default color of the X axis in the light theme has the smallest contrast.
    ///     With this opacity, the contrast is 1.24:1 between the axis and its plane, and 1.19:1 between the plane and the background.
    /// </remarks>
    private const double PlaneOpacity = 0.35;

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
        if (Picture is not ShapePicture shape || ShapeStyle is not { } style || Bounds is not { Width: > 0, Height: > 0 })
        {
            return;
        }

        var elements = shape.Elements.Select(element => (Element: element, Color: FindColor(style, element))).ToArray();
        var projection = CreateProjection(shape);
        using var raster = new SurfaceRaster(Bounds.Size, TopLevel.GetTopLevel(this)?.RenderScaling ?? 1);
        FillRaster(raster, elements, projection);

        var splitter = new LineSplitter(raster);
        var visibleElements = elements.Where(static item => item.Color is not null).Select(static item => (item.Element, Brush: new SolidColorBrush(item.Color.GetValueOrDefault()))).ToArray();

        foreach (var (element, brush) in visibleElements)
        {
            DrawBehindSurfaces(context, element, brush, splitter, projection);
        }

        using (context.PushOpacity((1 - style.TransparencyPercent / 100.0) * (shape.Kind is ShapeKind.Point ? PlaneOpacity : 1)))
        {
            DrawSurfaces(context, raster, visibleElements, projection);
        }

        foreach (var (element, brush) in visibleElements)
        {
            DrawInFrontOfSurfaces(context, element, brush, splitter, projection);
        }

        if (shape.Kind is ShapeKind.Point)
        {
            var center = projection.Origin;
            context.DrawEllipse(LineBrush, pen: null, center, ArrowExtensions.OriginRadius, ArrowExtensions.OriginRadius);
        }
    }

    private ShapeProjection CreateProjection(ShapePicture shape)
    {
        var (left, top) = (double.PositiveInfinity, double.PositiveInfinity);
        var (right, bottom) = (double.NegativeInfinity, double.NegativeInfinity);

        var elements = shape.Frame ?? shape.Elements;
        var diameter = elements.OfType<ShapeTube>().Max(static tube => tube.Diameter) ?? 0;

        foreach (var element in elements)
        {
            foreach (var point in GetPoints(element))
            {
                var place = ShapeProjection.Unit.Project(point);
                (left, top) = (Math.Min(left, place.X), Math.Min(top, place.Y));
                (right, bottom) = (Math.Max(right, place.X), Math.Max(bottom, place.Y));
            }
        }

        var area = new Rect(Bounds.Size).Deflate(new Thickness(Math.Min(Padding, Bounds.Width / 2), Math.Min(Padding, Bounds.Height / 2)));
        var scale = Math.Min(GetScale(area.Width, right - left + diameter), GetScale(area.Height, bottom - top + diameter));

        // A line that points to the viewer has no size in the drawing
        if (double.IsInfinity(scale))
        {
            scale = 1;
        }

        return new ShapeProjection(scale, area.Center - new Point(left + right, top + bottom) * (scale / 2));

        static double GetScale(double available, double size) => size > 0 ? available / size : double.PositiveInfinity;
    }

    private static IEnumerable<Vector3D> GetPoints(ShapeElement element)
    {
        return element switch
        {
            ShapeSurface surface => surface.Corners,
            ShapeEdges edges => edges.Lines.SelectMany(static line => line),
            ShapeCurves curves => curves.Lines.SelectMany(static line => line),
            ShapeAxis axis => [axis.End, -axis.End],
            // These figures begin on the figures above and have a length in pixels
            ShapeTube or ShapeTriangles or ShapeDirections or ShapeNormal or ShapeCornerAxes => []
        };
    }

    private static Color? FindColor(ShapeStyle style, ShapeElement element)
    {
        // A plane of a point is visible together with its axis
        var isVisible = FindPart(element.Part) is not { IsVisible: false } && FindPart(element.ColorPart) is not { IsVisible: false };

        return isVisible && Color.TryParse(FindPart(element.ColorPart)?.Color ?? style.Color, out var color) ? color : null;

        ShapePartStyle? FindPart(ShapePart part) => style.Parts?.FirstOrDefault(item => item.Part == part);
    }

    // A surface without a color hides the edges behind it, because these edges have another form
    private static void FillRaster(SurfaceRaster raster, IEnumerable<(ShapeElement Element, Color? Color)> elements, ShapeProjection projection)
    {
        foreach (var (element, color) in elements)
        {
            if (element is not ShapeSurface surface || surface.Part is ShapePart.Planes && color is null)
            {
                continue;
            }

            var tones = GetTones(surface);

            for (var index = 0; index < surface.Corners.Length; index += 3)
            {
                raster.Add(
                    projection.Project(surface.Corners[index]),
                    projection.Project(surface.Corners[index + 1]),
                    projection.Project(surface.Corners[index + 2]),
                    color is { } value ? ShapeLight.Shade(value, tones[index / 3]) : null);
            }
        }
    }

    // The lightest triangle has exactly the color that a person sets
    private static double[] GetTones(ShapeSurface surface)
    {
        var tones = new double[surface.Corners.Length / 3];
        for (var index = 0; index < tones.Length; index++)
        {
            tones[index] = ShapeLight.GetTone(surface.Corners[index * 3], surface.Corners[index * 3 + 1], surface.Corners[index * 3 + 2]);
        }

        var lightestTone = tones.DefaultIfEmpty(1).Max();

        return Array.ConvertAll(tones, tone => tone / lightestTone);
    }

    private static void DrawBehindSurfaces(DrawingContext context, ShapeElement element, IBrush brush, LineSplitter splitter, ShapeProjection projection)
    {
        IReadOnlyList<Vector3D[]> lines = element switch
        {
            ShapeEdges edges => edges.Lines,
            ShapeAxis axis => [[-axis.End, default]],
            _ => []
        };

        var dashes = lines.SelectMany(line => splitter.Split(projection.ProjectLine(line))).Where(static part => part.Visibility is LineVisibility.Hidden).SelectMany(static part => part.Points.Dash());
        context.DrawGeometry(brush: null, new Pen(brush, NarrowThickness), CreateGeometry(dashes));
    }

    private static void DrawSurfaces(DrawingContext context, SurfaceRaster raster, IEnumerable<(ShapeElement Element, SolidColorBrush Brush)> elements, ShapeProjection projection)
    {
        foreach (var (element, brush) in elements)
        {
            if (element is ShapeTube tube)
            {
                var pen = tube.Diameter is { } diameter ? new Pen(brush, diameter * projection.Scale, lineJoin: PenLineJoin.Round) : CreatePen(brush, TubeThickness);
                context.DrawGeometry(brush: null, pen, CreateGeometry(ProjectLines(tube.Lines, projection)));
            }
        }

        raster.Draw(context);
    }

    private static void DrawInFrontOfSurfaces(DrawingContext context, ShapeElement element, IBrush brush, LineSplitter splitter, ShapeProjection projection)
    {
        switch (element)
        {
            case ShapeEdges edges:
                DrawVisibleParts(context, brush, edges.Lines.SelectMany(line => splitter.Split(projection.ProjectLine(line))), WideThickness);
                break;
            case ShapeTriangles triangles:
                DrawTriangles(context, brush, triangles, splitter, projection);
                break;
            case ShapeCurves curves:
                context.DrawGeometry(brush: null, CreatePen(brush, CurveThickness), CreateGeometry(ProjectLines(curves.Lines, projection)));
                break;
            case ShapeDirections directions:
                foreach (var line in directions.Lines)
                {
                    DrawDirections(context, brush, projection.ProjectLine(line));
                }

                break;
            case ShapeNormal normal:
                DrawDirection(context, brush, normal.Origin, normal.Direction, ArrowExtensions.VectorThickness, projection);
                break;
            case ShapeCornerAxes axes:
                foreach (var direction in new[] { new Vector3D(axes.Sign, 0, 0), new Vector3D(0, axes.Sign, 0), new Vector3D(0, 0, axes.Sign) })
                {
                    DrawDirection(context, brush, axes.Corner, direction, WideThickness, projection);
                }

                break;
            case ShapeAxis axis:
                DrawVisibleParts(context, brush, splitter.Split(projection.ProjectLine([-axis.End, default])), NarrowThickness);
                DrawAxis(context, brush, projection.Origin, projection.Project(axis.End).ToPoint());
                break;
        }
    }

    private static void DrawVisibleParts(DrawingContext context, IBrush brush, IEnumerable<LinePart> parts, double outlineThickness)
    {
        var lines = parts.ToLookup(static part => part.Visibility, static part => (IReadOnlyList<Point>)part.Points);

        context.DrawGeometry(brush: null, CreatePen(brush, NarrowThickness), CreateGeometry(lines[LineVisibility.Inner]));
        context.DrawGeometry(brush: null, CreatePen(brush, outlineThickness), CreateGeometry(lines[LineVisibility.Outer]));
    }

    private static void DrawTriangles(DrawingContext context, IBrush brush, ShapeTriangles triangles, LineSplitter splitter, ShapeProjection projection)
    {
        var innerLines = new List<IReadOnlyList<Point>>();
        var outerLines = new List<IReadOnlyList<Point>>();

        for (var index = 0; index < triangles.Corners.Length; index += 3)
        {
            var (first, second, third) = (projection.Project(triangles.Corners[index]), projection.Project(triangles.Corners[index + 1]), projection.Project(triangles.Corners[index + 2]));
            var isDense = GetHeight(first.ToPoint(), second.ToPoint(), third.ToPoint()) < MinTriangleHeight;

            foreach (var (start, end) in new[] { (first, second), (second, third), (third, first) })
            {
                foreach (var part in splitter.Split([start, end]))
                {
                    if (part.Visibility is LineVisibility.Outer)
                    {
                        outerLines.Add(part.Points);
                    }
                    else if (part.Visibility is LineVisibility.Inner && !isDense)
                    {
                        innerLines.Add(part.Points);
                    }
                }
            }
        }

        context.DrawGeometry(brush: null, CreatePen(brush, TriangleThickness), CreateGeometry(innerLines));
        context.DrawGeometry(brush: null, CreatePen(brush, WideThickness), CreateGeometry(outerLines));
    }

    private static double GetHeight(Point first, Point second, Point third)
    {
        var area = Math.Abs((second.X - first.X) * (third.Y - first.Y) - (second.Y - first.Y) * (third.X - first.X));
        var longestSide = Math.Max(Point.Distance(first, second), Math.Max(Point.Distance(second, third), Point.Distance(third, first)));

        return longestSide > 0 ? area / longestSide : 0;
    }

    // Each straight part that is longer than two heads has a head in its middle. A curve of short parts has one head.
    private static void DrawDirections(DrawingContext context, IBrush brush, Vector3D[] line)
    {
        var points = Array.ConvertAll(line, static place => place.ToPoint());
        var headLength = ArrowExtensions.GetHeadLength(ArrowExtensions.VectorThickness);
        var segments = points.Zip(points.Skip(1)).Where(segment => Point.Distance(segment.First, segment.Second) >= 2 * headLength).ToArray();

        if (segments.Length == 0)
        {
            var (place, index) = points.FindPlace(points.GetLength() / 2);
            var direction = line[index + 1] - line[index];
            context.DrawDirection(brush, place, direction.ToPoint(), ArrowExtensions.VectorThickness, direction.Z > 0);
            return;
        }

        foreach (var (start, end) in segments)
        {
            context.DrawDirection(brush, (start + end) / 2, end - start, ArrowExtensions.VectorThickness, isTowardViewer: false);
        }
    }

    // The length is constant, because an arrow shows a direction and has no size in the model
    private static void DrawDirection(DrawingContext context, IBrush brush, Vector3D origin, Vector3D direction, double thickness, ShapeProjection projection)
    {
        var start = projection.Project(origin).ToPoint();
        var vector = ShapeProjection.Unit.Project(direction);
        var length = ArrowExtensions.GetArrowLength(thickness);
        var projectedLength = Point.Distance(default, vector.ToPoint());

        // A vector near the direction to the viewer has a short projection
        var end = projectedLength * length < ArrowExtensions.GetHeadLength(thickness) ? start : start + vector.ToPoint() / projectedLength * length;
        context.DrawArrow(brush, start, end, thickness, vector.Z > 0);
    }

    // The head of a short axis occupies the same part of the axis as the head of a normal
    private static void DrawAxis(DrawingContext context, IBrush brush, Point origin, Point end)
    {
        var length = Point.Distance(origin, end);
        var thickness = Math.Min(WideThickness, WideThickness * length / ArrowExtensions.GetArrowLength(WideThickness));
        context.DrawArrow(brush, origin, end, thickness, isTowardViewer: false);
    }

    private static Pen CreatePen(IBrush brush, double thickness)
    {
        return new Pen(brush, thickness, lineCap: PenLineCap.Round, lineJoin: PenLineJoin.Round);
    }

    private static IEnumerable<IReadOnlyList<Point>> ProjectLines(IEnumerable<Vector3D[]> lines, ShapeProjection projection)
    {
        return lines.Select(line => Array.ConvertAll(projection.ProjectLine(line), static place => place.ToPoint()));
    }

    private static StreamGeometry CreateGeometry(IEnumerable<IReadOnlyList<Point>> lines)
    {
        var geometry = new StreamGeometry();
        using var context = geometry.Open();

        foreach (var line in lines)
        {
            context.BeginFigure(line[0], isFilled: false);

            foreach (var point in line.Skip(1))
            {
                context.LineTo(point);
            }

            context.EndFigure(isClosed: line[0] == line[^1]);
        }

        return geometry;
    }
}
