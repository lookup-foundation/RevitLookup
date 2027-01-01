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
///     Represents the main window of Revit in a system without Revit.
/// </summary>
internal sealed class MissingRevitMainWindow : IRevitMainWindow
{
    /// <inheritdoc />
    public PixelPoint? FindDisplayCenter()
    {
        return null;
    }

    /// <inheritdoc />
    public IDisposable? PlaceAbove(Window window)
    {
        return null;
    }
}
