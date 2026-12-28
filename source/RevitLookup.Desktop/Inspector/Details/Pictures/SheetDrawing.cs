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
///     Represents a control that draws a sheet and the places of the views on it.
/// </summary>
internal sealed class SheetDrawing : PictureDrawing
{
    private const double HorizontalPadding = 20;
    private const double TopPadding = 12;
    private const double FillOpacity = 0.5;
    private const double SheetOpacity = 0.4;

    /// <inheritdoc />
    public override void Render(DrawingContext context)
    {
        if (Picture is not SheetPicture picture)
        {
            return;
        }

        var sheet = picture.Sheet;
        var area = new Rect(HorizontalPadding, TopPadding, Math.Max(Bounds.Width - 2 * HorizontalPadding, 0), Math.Max(Bounds.Height - 3 * TopPadding - LabelHeight, 0));
        var scale = Math.Min(area.Width / sheet.WidthMillimeters, area.Height / sheet.HeightMillimeters);
        var frame = area.CenterRect(new Rect(0, 0, sheet.WidthMillimeters * scale, sheet.HeightMillimeters * scale));

        using (context.PushOpacity(SheetOpacity))
        {
            context.DrawRectangle(new Pen(LineBrush), frame);
        }

        using (context.PushClip(frame))
        {
            foreach (var viewport in sheet.Viewports)
            {
                // The vertical axis of a sheet points up
                var top = frame.Bottom - (viewport.YMillimeters + viewport.HeightMillimeters) * scale;
                DrawViewport(context, new Rect(frame.X + viewport.XMillimeters * scale, top, viewport.WidthMillimeters * scale, viewport.HeightMillimeters * scale));
            }
        }

        DrawCaption(context, picture.Caption);
    }

    private void DrawViewport(DrawingContext context, Rect bounds)
    {
        using (context.PushOpacity(FillOpacity))
        {
            context.DrawRectangle(AccentBrush, pen: null, bounds);
        }

        context.DrawRectangle(new Pen(AccentBrush), bounds);
    }
}
