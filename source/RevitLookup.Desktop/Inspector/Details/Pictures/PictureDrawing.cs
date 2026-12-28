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
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace RevitLookup.Desktop.Inspector.Details.Pictures;

/// <summary>
///     Represents a control that draws a <see cref="Pictures.Picture" />.
/// </summary>
internal abstract partial class PictureDrawing : Control
{
    /// <summary>
    ///     The height of the line below a drawing.
    /// </summary>
    protected const double LabelHeight = 16;

    private const double LabelFontSize = 12;
    private const double CaptionBottomPadding = 8;

    static PictureDrawing()
    {
        AffectsRender<PictureDrawing>(PictureProperty, AccentBrushProperty, LineBrushProperty, LabelBrushProperty);
    }

    /// <summary>
    ///     Gets or sets the picture.
    /// </summary>
    [GeneratedStyledProperty]
    public partial Picture? Picture { get; set; }

    /// <summary>
    ///     Gets or sets the brush of the value.
    /// </summary>
    [GeneratedStyledProperty]
    public partial IBrush? AccentBrush { get; set; }

    /// <summary>
    ///     Gets or sets the brush of the lines around the value.
    /// </summary>
    [GeneratedStyledProperty]
    public partial IBrush? LineBrush { get; set; }

    /// <summary>
    ///     Gets or sets the brush of the texts.
    /// </summary>
    [GeneratedStyledProperty]
    public partial IBrush? LabelBrush { get; set; }

    /// <summary>
    ///     Converts a point of the model to a point of an axonometric drawing.
    /// </summary>
    /// <param name="x">The first coordinate.</param>
    /// <param name="y">The second coordinate.</param>
    /// <param name="z">The third coordinate.</param>
    /// <returns>The point in the scale of the model.</returns>
    protected static Point Project(double x, double y, double z)
    {
        return new Point((x + y) * Math.Cos(Math.PI / 6), (x - y) * Math.Sin(Math.PI / 6) - z);
    }

    /// <summary>
    ///     Creates the head of an arrow.
    /// </summary>
    /// <param name="tip">The middle of the head.</param>
    /// <param name="direction">The unit vector of the arrow.</param>
    /// <param name="size">The distance from the middle of the head to its ends.</param>
    /// <returns>The triangle.</returns>
    protected static PolylineGeometry CreateArrowHead(Point tip, Point direction, double size)
    {
        var forward = direction * size;
        var side = new Point(-forward.Y, forward.X);

        return new PolylineGeometry([tip + forward, tip - forward + side, tip - forward - side], isFilled: true);
    }

    /// <summary>
    ///     Draws a text in the middle of the line below the drawing.
    /// </summary>
    /// <param name="context">The context of the drawing.</param>
    /// <param name="text">The text.</param>
    protected void DrawCaption(DrawingContext context, string text)
    {
        var label = CreateLabel(text);
        context.DrawText(label, new Point((Bounds.Width - label.Width) / 2, Bounds.Height - label.Height - CaptionBottomPadding));
    }

    /// <summary>
    ///     Creates a text for the drawing.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with its size.</returns>
    protected FormattedText CreateLabel(string text)
    {
        return new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(TextElement.GetFontFamily(this)), LabelFontSize, LabelBrush);
    }
}
