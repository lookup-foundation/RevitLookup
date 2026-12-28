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
    ///     The width of a layer that is too thin for the scale of the drawing.
    /// </summary>
    private const double MinLayerWidth = 6;

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        if (Picture is not LayersPicture { Layers: var layers, Thickness: var thickness })
        {
            return;
        }

        var area = new Rect(HorizontalPadding, TopPadding, Math.Max(Bounds.Width - 2 * HorizontalPadding, 0), Math.Max(Bounds.Height - 2 * TopPadding - LabelHeight, 0));
        var totalWidth = layers.Sum(layer => layer.Width);
        var widths = layers.Select(layer => totalWidth > 0 ? Math.Max(layer.Width / totalWidth * area.Width, MinLayerWidth) : MinLayerWidth).ToArray();
        var scale = area.Width / widths.Sum();
        var left = area.X;

        foreach (var (layer, width) in layers.Zip(widths))
        {
            DrawLayer(context, layer, new Rect(left, area.Y, width * scale, area.Height));
            left += width * scale;
        }

        var labelTop = Bounds.Height - LabelHeight - LabelPadding;
        var exterior = CreateLabel("Exterior");
        var total = CreateLabel(thickness);
        var interior = CreateLabel("Interior");

        // A thickness with all digits is longer than the space between the other labels of a narrow pane
        total.MaxTextWidth = Math.Max(area.Width - 2 * (Math.Max(exterior.Width, interior.Width) + LabelPadding), 1);
        total.MaxLineCount = 1;
        total.Trimming = TextTrimming.CharacterEllipsis;

        context.DrawText(exterior, new Point(area.X, labelTop));
        context.DrawText(total, new Point(area.Center.X - total.Width / 2, labelTop));
        context.DrawText(interior, new Point(area.Right - interior.Width, labelTop));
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
