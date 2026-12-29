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

namespace RevitLookup.Desktop.Windows.Placement;

/// <summary>
///     Represents the place and the size of a window.
/// </summary>
internal sealed record WindowPlacement
{
    /// <summary>
    ///     The name of the file with the last placement.
    /// </summary>
    public const string FileName = "Window.json";

    /// <summary>
    ///     The smallest width of the main window in device-independent pixels.
    /// </summary>
    public const double MinimumWidth = 800;

    /// <summary>
    ///     The smallest height of the main window in device-independent pixels.
    /// </summary>
    public const double MinimumHeight = 560;

    /// <summary>
    ///     Gets or initializes the left edge in pixels of the desktop, or <see langword="null" /> for the center of a display.
    /// </summary>
    public int? X { get; init; }

    /// <summary>
    ///     Gets or initializes the top edge in pixels of the desktop, or <see langword="null" /> for the center of a display.
    /// </summary>
    public int? Y { get; init; }

    /// <summary>
    ///     Gets or initializes the width in device-independent pixels.
    /// </summary>
    public double Width { get; init; } = 1400;

    /// <summary>
    ///     Gets or initializes the height in device-independent pixels.
    /// </summary>
    public double Height { get; init; } = 860;

    /// <summary>
    ///     Gets or initializes a value indicating whether the window is maximized.
    /// </summary>
    /// <remarks>The place and the size are the ones of the restored window.</remarks>
    public bool IsMaximized { get; init; }
}
