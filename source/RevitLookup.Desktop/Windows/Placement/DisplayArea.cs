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

namespace RevitLookup.Desktop.Windows.Placement;

/// <summary>
///     Represents the part of a display without the taskbar.
/// </summary>
/// <param name="Bounds">The bounds in pixels of the desktop.</param>
/// <param name="Scaling">The number of pixels in a device-independent pixel.</param>
internal readonly record struct DisplayArea(PixelRect Bounds, double Scaling)
{
    /// <summary>
    ///     Finds the place of a window on the connected displays.
    /// </summary>
    /// <param name="placement">The requested place and size.</param>
    /// <param name="displays">The displays, with the primary one first.</param>
    /// <param name="fallbackCenter">The center of the display for a place outside the connected ones, or <see langword="null" /> for the primary display.</param>
    /// <returns>The place inside one display. A place on a disconnected display becomes the center of the selected one.</returns>
    public static WindowPlacement Constrain(WindowPlacement placement, IReadOnlyList<DisplayArea> displays, PixelPoint? fallbackCenter)
    {
        foreach (var display in displays)
        {
            if (display.ContainsCenter(placement))
            {
                return display.Clamp(placement);
            }
        }

        var fallbackDisplay = displays.FirstOrDefault(display => fallbackCenter is { } center && display.Bounds.Contains(center), displays[0]);

        return fallbackDisplay.Clamp(fallbackDisplay.Center(placement));
    }

    private bool ContainsCenter(WindowPlacement placement)
    {
        if (placement is not { X: { } x, Y: { } y })
        {
            return false;
        }

        var size = PixelSize.FromSize(new Size(placement.Width, placement.Height), Scaling);

        return Bounds.Contains(new PixelRect(new PixelPoint(x, y), size).Center);
    }

    private WindowPlacement Center(WindowPlacement placement)
    {
        var size = PixelSize.FromSize(new Size(placement.Width, placement.Height), Scaling);
        var bounds = Bounds.CenterRect(new PixelRect(size));

        return placement with { X = bounds.X, Y = bounds.Y };
    }

    private WindowPlacement Clamp(WindowPlacement placement)
    {
        var width = Math.Min(placement.Width, Bounds.Width / Scaling);
        var height = Math.Min(placement.Height, Bounds.Height / Scaling);
        var size = PixelSize.FromSize(new Size(width, height), Scaling);

        return placement with
        {
            X = Math.Clamp(placement.X!.Value, Bounds.X, Math.Max(Bounds.X, Bounds.Right - size.Width)),
            Y = Math.Clamp(placement.Y!.Value, Bounds.Y, Math.Max(Bounds.Y, Bounds.Bottom - size.Height)),
            Width = width,
            Height = height
        };
    }
}
