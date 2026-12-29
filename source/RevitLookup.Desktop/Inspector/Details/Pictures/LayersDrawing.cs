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
using Avalonia.Media.Immutable;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents a control that draws a section through the layers of a compound structure.
/// </summary>
internal sealed class LayersDrawing : PictureDrawing
{
    private const double HorizontalPadding = 20;
    private const double TopPadding = 12;
    private const double LabelPadding = 6;
    private const double LineOpacity = 0.4;

    /// <summary>
    ///     The space between two labels. It is wider than the space between two words of a label.
    /// </summary>
    private const double LabelSpacing = 8;

    /// <summary>
    ///     The largest error of the calculated width of a label.
    /// </summary>
    private const double LayoutTolerance = 0.01;

    /// <summary>
    ///     The width of a layer that is too thin for the scale of the drawing.
    /// </summary>
    private const double MinLayerWidth = 6;

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        if (Picture is not LayersPicture { Layers: var layers })
        {
            return;
        }

        var labels = CreateLabels(Bounds.Size);
        var area = GetArea(Bounds.Size).WithHeight(Math.Max(labels.Min(label => label.Position.Y) - LabelPadding - TopPadding, 0));
        var totalWidth = layers.Sum(layer => layer.Width);
        var widths = layers.Select(layer => totalWidth > 0 ? Math.Max(layer.Width / totalWidth * area.Width, MinLayerWidth) : MinLayerWidth).ToArray();
        var scale = area.Width / widths.Sum();
        var left = area.X;

        foreach (var (layer, width) in layers.Zip(widths))
        {
            DrawLayer(context, layer, new Rect(left, area.Y, width * scale, area.Height));
            left += width * scale;
        }

        foreach (var label in labels)
        {
            context.DrawText(label.Text, label.Position);
        }
    }

    /// <summary>
    ///     Creates the labels below the layers.
    /// </summary>
    /// <param name="size">The size of the drawing.</param>
    /// <returns>The label of the exterior side, the total thickness, and the label of the interior side, or an empty list without a <see cref="LayersPicture" />.</returns>
    internal IReadOnlyList<DrawingLabel> CreateLabels(Size size)
    {
        if (Picture is not LayersPicture { Thickness: var thickness })
        {
            return [];
        }

        var area = GetArea(size);
        var top = size.Height - LabelHeight - LabelPadding;
        var exterior = CreateLabel("Exterior");
        var total = CreateLabel(thickness);
        var interior = CreateLabel("Interior");

        // In a narrow pane, the outer labels use the space beside the drawing
        var missingWidth = exterior.Width + total.Width + interior.Width + 2 * LabelSpacing - area.Width;
        var labels = area.Inflate(new Thickness(Math.Clamp(missingWidth / 2, 0, HorizontalPadding - LabelPadding), 0));
        var totalLeft = labels.X + exterior.Width + LabelSpacing;
        var totalRight = labels.Right - interior.Width - LabelSpacing;
        var outerTop = top;

        // A thickness that is longer than the space between the outer labels has its own line below them
        if (total.Width > totalRight - totalLeft + LayoutTolerance)
        {
            outerTop -= LabelHeight;
            totalLeft = labels.X;
            totalRight = labels.Right;
            total.MaxTextWidth = Math.Max(labels.Width, 1);
            total.MaxLineCount = 1;
            total.Trimming = TextTrimming.CharacterEllipsis;
        }

        return
        [
            new DrawingLabel(exterior, new Point(labels.X, outerTop)),
            new DrawingLabel(total, new Point(Math.Max(Math.Min(area.Center.X - total.Width / 2, totalRight - total.Width), totalLeft), top)),
            new DrawingLabel(interior, new Point(labels.Right - interior.Width, outerTop))
        ];
    }

    private static Rect GetArea(Size size)
    {
        return new Rect(HorizontalPadding, TopPadding, Math.Max(size.Width - 2 * HorizontalPadding, 0), Math.Max(size.Height - 2 * TopPadding - LabelHeight, 0));
    }

    private void DrawLayer(DrawingContext context, LayerItem layer, Rect bounds)
    {
        if (layer.Color is { } color)
        {
            context.FillRectangle(new ImmutableSolidColorBrush(color), bounds);
        }

        using (context.PushOpacity(LineOpacity))
        {
            context.DrawRectangle(new Pen(LineBrush), bounds);
        }
    }
}
