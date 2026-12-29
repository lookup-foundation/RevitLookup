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

    /// <summary>
    ///     The space between two labels. It is wider than the space between two words of a label.
    /// </summary>
    protected const double LabelSpacing = 8;

    private const double LabelFontSize = 12;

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
    ///     Creates a text for the drawing.
    /// </summary>
    /// <param name="text">The text.</param>
    /// <returns>The text with its size.</returns>
    protected FormattedText CreateLabel(string text)
    {
        return new FormattedText(text, CultureInfo.InvariantCulture, FlowDirection.LeftToRight, new Typeface(TextElement.GetFontFamily(this)), LabelFontSize, LabelBrush);
    }

    /// <summary>
    ///     Limits the width of a text to one line with an ellipsis at its end.
    /// </summary>
    /// <param name="label">The text.</param>
    /// <param name="maxWidth">The largest width.</param>
    protected static void Trim(FormattedText label, double maxWidth)
    {
        label.MaxTextWidth = Math.Max(maxWidth, 1);
        label.MaxLineCount = 1;
        label.Trimming = TextTrimming.CharacterEllipsis;
    }
}
