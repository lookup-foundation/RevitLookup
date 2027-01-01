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

namespace RevitLookup.Desktop.Windows.Placement;

/// <summary>
///     Represents the main window of Revit.
/// </summary>
internal interface IRevitMainWindow
{
    /// <summary>
    ///     Finds the display with the main window of Revit.
    /// </summary>
    /// <returns>The center of the display in pixels of the desktop, or <see langword="null" /> if Revit has no window.</returns>
    PixelPoint? FindDisplayCenter();

    /// <summary>
    ///     Places a window directly in front of the main window of Revit each time when Revit becomes active.
    /// </summary>
    /// <param name="window">The visible window.</param>
    /// <returns>The object that ends the placement when the caller disposes it, or <see langword="null" /> if Revit has no window.</returns>
    /// <remarks>The dialogs of Revit and the other applications cover the window.</remarks>
    IDisposable? PlaceAbove(Window window);
}
