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
using RevitLookup.Desktop.Windows.Placement;

namespace RevitLookup.Desktop.Testing.Windows;

/// <summary>
///     Represents a main window of Revit that records the windows above it.
/// </summary>
internal sealed class FakeRevitWindow : IRevitWindow
{
    private readonly List<Window> _windowsAbove = [];

    /// <summary>
    ///     Gets or sets the center of the display with Revit.
    /// </summary>
    public PixelPoint? DisplayCenter { get; set; }

    /// <summary>
    ///     Gets the windows in front of the main window of Revit.
    /// </summary>
    public IReadOnlyList<Window> WindowsAbove => _windowsAbove;

    /// <inheritdoc />
    public PixelPoint? FindDisplayCenter()
    {
        return DisplayCenter;
    }

    /// <inheritdoc />
    public IDisposable? PlaceAbove(Window window)
    {
        _windowsAbove.Add(window);

        return new Placement(() => _windowsAbove.Remove(window));
    }

    /// <summary>
    ///     Represents the end of a placement.
    /// </summary>
    /// <param name="end">The action that ends the placement.</param>
    private sealed class Placement(Action end) : IDisposable
    {
        /// <inheritdoc />
        public void Dispose()
        {
            end();
        }
    }
}
