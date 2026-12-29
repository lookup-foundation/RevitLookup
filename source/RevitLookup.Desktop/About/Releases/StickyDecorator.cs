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
using Avalonia.Layout;
using Avalonia.Media;

namespace RevitLookup.Desktop.About.Releases;

/// <summary>
///     Moves its child down with the viewport, as <c>position: sticky</c> in CSS.
/// </summary>
/// <remarks>The child is at the top of the decorator and never moves outside it.</remarks>
internal sealed class StickyDecorator : Decorator
{
    private readonly TranslateTransform _offset = new();

    /// <summary>
    ///     Initializes a new instance of the <see cref="StickyDecorator" /> class.
    /// </summary>
    public StickyDecorator()
    {
        EffectiveViewportChanged += OnEffectiveViewportChanged;
    }

    private void OnEffectiveViewportChanged(object? sender, EffectiveViewportChangedEventArgs eventArgs)
    {
        if (Child is not { } child)
        {
            return;
        }

        child.RenderTransform = _offset;
        _offset.Y = Math.Clamp(eventArgs.EffectiveViewport.Top, min: 0, Math.Max(0, Bounds.Height - child.Bounds.Height - Padding.Top - Padding.Bottom));
    }
}
