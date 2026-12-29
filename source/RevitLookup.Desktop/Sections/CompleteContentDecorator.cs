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

namespace RevitLookup.Desktop.Sections;

/// <summary>
///     Represents a decorator that shows its complete child, or an empty place if the available width is too small for the child.
/// </summary>
internal sealed class CompleteContentDecorator : Decorator
{
    private double _childWidth;

    /// <summary>
    ///     Initializes a new instance of the <see cref="CompleteContentDecorator" /> class.
    /// </summary>
    public CompleteContentDecorator()
    {
        ClipToBounds = true;
    }

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var size = base.MeasureOverride(availableSize.WithWidth(double.PositiveInfinity));

        _childWidth = size.Width <= availableSize.Width ? size.Width : 0;

        return size.WithWidth(_childWidth);
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        base.ArrangeOverride(finalSize.WithWidth(_childWidth));

        return finalSize;
    }
}
