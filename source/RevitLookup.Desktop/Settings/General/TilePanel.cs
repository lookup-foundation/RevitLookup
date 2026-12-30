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

using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;

namespace RevitLookup.Desktop.Settings.General;

/// <summary>
///     Represents a grid of equal tiles in which the arrow keys select a tile.
/// </summary>
/// <remarks>A tile is measured with its own width, and a picture in the tile scales to this width.</remarks>
internal sealed class TilePanel : UniformGrid, INavigableContainer
{
    /// <inheritdoc />
    IInputElement? INavigableContainer.GetControl(NavigationDirection direction, IInputElement? from, bool wrap)
    {
        var index = from is Control control ? Children.IndexOf(control) : -1;

        return direction switch
        {
            NavigationDirection.First => Children.FirstOrDefault(),
            NavigationDirection.Last => Children.LastOrDefault(),
            NavigationDirection.Left or NavigationDirection.Up => Children.ElementAtOrDefault(index - 1),
            NavigationDirection.Right or NavigationDirection.Down => Children.ElementAtOrDefault(index + 1),
            _ => null
        };
    }
}
