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
///     Represents a control that draws a point and its coordinates between the axes of the model.
/// </summary>
/// <remarks>
///     The axes have one scale, as in the model: with a scale for each axis, the points (30, 12, 0.1) and (5, 5, 3) have the same drawing.
///     A coordinate that is too short for the scale has a visible length, as a bar with <c>minBarLength</c> in Chart.js: https://github.com/chartjs/Chart.js/blob/66e2ac84bcaa228c17adf8f797021012e63faec6/src/controllers/controller.bar.ts#L750
/// </remarks>
internal sealed class PointDrawing : AxesDrawing
{
    /// <summary>
    ///     The radius of the point.
    /// </summary>
    /// <remarks>A point of a 3D chart in Plotly has a diameter of 8: https://github.com/plotly/plotly.js/blob/c9f647821a5aa7669cd6f25dbdecf4dc4beaced1/src/traces/scatter3d/attributes.js#L134</remarks>
    private const double PointRadius = 4;

    /// <summary>
    ///     The length of an axis for which the labels of X and Y have different rows.
    /// </summary>
    private const double MinAxisLength = LabelHeight - LabelDistance;

    /// <summary>
    ///     The length of an axis for which a coordinate can have the length of a dash.
    /// </summary>
    private const double VisibleAxisLength = LineExtensions.DashLength * AxisLength + PointRadius;

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        if (Picture is not PointPicture point)
        {
            return;
        }

        var layout = CreateLayout(point, Bounds.Size);
        var origin = layout.Axes.Origin;

        foreach (var ((_, direction), coordinate) in Axes.Zip(point.Coordinates))
        {
            if (coordinate.Value < 0)
            {
                context.DrawLine(new Pen(LabelBrush, AxisThickness), origin, layout.Axes.Project(-direction).ToPoint());
            }

            context.DrawArrow(LabelBrush, origin, layout.Axes.Project(direction).ToPoint(), AxisThickness, isTowardViewer: false);
        }

        foreach (var label in layout.Labels)
        {
            context.DrawText(label.Text, label.Position);
        }

        DrawDashes(context, layout.FirstCoordinate, layout.Foot);
        DrawDashes(context, layout.SecondCoordinate, layout.Foot);
        DrawDashes(context, layout.Foot, layout.Place);
        context.DrawEllipse(AccentBrush, pen: null, layout.Place, PointRadius, PointRadius);
    }

    /// <summary>
    ///     Calculates the places of the point, its coordinates, and the labels.
    /// </summary>
    /// <param name="point">The point.</param>
    /// <param name="size">The size of the drawing.</param>
    /// <returns>The places. The point is nearer to the origin than the ends of the axes, and the labels are farther.</returns>
    internal PointLayout CreateLayout(PointPicture point, Size size)
    {
        var names = Axes.Select(axis => CreateLabel(axis.Name)).ToArray();
        var values = point.Coordinates.Select(coordinate => CreateLabel(coordinate.Text)).ToArray();
        var axes = CreateProjection(size);

        // The labels are on the right side, and only a negative coordinate requires the left side
        var horizontalShare = ShapeProjection.Unit.Project(Axes[0].Direction).X;
        var sideCount = point.X.Value < 0 || point.Y.Value < 0 ? 2 : 1;
        var nameWidth = LabelDistance * horizontalShare + names.Max(static name => name.Width) / 2 + LabelSpacing;
        var freeWidth = size.Width - 2 * Padding - nameWidth;
        var valueWidth = values.Max(static value => value.Width);
        if (valueWidth > freeWidth - MinAxisLength * horizontalShare * sideCount)
        {
            valueWidth = freeWidth - VisibleAxisLength * horizontalShare * sideCount;
        }

        var axisLength = Math.Min((freeWidth - valueWidth) / (horizontalShare * sideCount), axes.Scale);
        var contentWidth = axisLength * horizontalShare * sideCount + nameWidth + valueWidth;
        var originX = (size.Width - contentWidth) / 2 + axisLength * horizontalShare * (sideCount - 1);
        axes = new ShapeProjection(axisLength, axes.Origin.WithX(originX));

        var projection = axes with { Scale = Math.Max(axisLength - PointRadius, 0) / AxisLength };
        var vector = Fit(new Vector3D(point.X.Value, point.Y.Value, point.Z.Value), LineExtensions.DashLength / projection.Scale);

        return new PointLayout
        {
            Axes = axes,
            Place = projection.Project(vector).ToPoint(),
            Foot = projection.Project(new Vector3D(vector.X, vector.Y, 0)).ToPoint(),
            FirstCoordinate = projection.Project(new Vector3D(vector.X, 0, 0)).ToPoint(),
            SecondCoordinate = projection.Project(new Vector3D(0, vector.Y, 0)).ToPoint(),
            Labels = CreateLabels(axes, names, values, valueWidth)
        };
    }

    private static DrawingLabel[] CreateLabels(ShapeProjection axes, FormattedText[] names, FormattedText[] values, double valueWidth)
    {
        var centers = Axes.Select(axis => GetLabelCenter(axes, axis.Direction)).ToArray();

        // Short axes have less space between the labels of Y and Z than the height of a label
        centers[2] = centers[2].WithY(Math.Min(centers[2].Y, centers[1].Y - LabelHeight));

        return [.. centers.SelectMany((center, index) => CreateRow(center, names[index], values[index]))];

        IEnumerable<DrawingLabel> CreateRow(Point center, FormattedText name, FormattedText value)
        {
            if (value.Width > valueWidth)
            {
                Trim(value, valueWidth);
            }

            yield return new DrawingLabel(name, center - new Point(name.Width / 2, name.Height / 2));
            yield return new DrawingLabel(value, center + new Point(name.Width / 2 + LabelSpacing, -value.Height / 2));
        }
    }

    // The result has a length of up to 1. A coordinate that isn't zero is visible beside a much longer one.
    private static Vector3D Fit(Vector3D vector, double minCoordinate)
    {
        if (vector.Length == 0)
        {
            return vector;
        }

        var direction = Vector3D.Normalize(vector);
        var visibleVector = new Vector3D(Extend(direction.X), Extend(direction.Y), Extend(direction.Z));

        return visibleVector * (1 / Math.Max(visibleVector.Length, 1));

        double Extend(double coordinate) => coordinate == 0 ? 0 : Math.CopySign(Math.Max(Math.Abs(coordinate), Math.Min(minCoordinate, 1)), coordinate);
    }
}
