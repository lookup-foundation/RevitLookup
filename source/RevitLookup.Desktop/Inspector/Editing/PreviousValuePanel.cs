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

namespace RevitLookup.Desktop.Inspector.Editing;

/// <summary>
///     Arranges the value of a row and the badge with its previous text beside it.
/// </summary>
/// <remarks>
///     The first child is the value, and the second one is the badge.
///     The value receives the space first. A shorter badge ends with an ellipsis. Its width is 0 if the panel has no space for its label.
///     The left edge of the badge depends only on the value, because the buttons of a row under the pointer reduce the width of the panel.
/// </remarks>
internal sealed class PreviousValuePanel : Panel
{
    /// <summary>
    ///     The measured width of the badge with the text "Previous:…".
    /// </summary>
    private const double MinimumBadgeWidth = 78;

    /// <summary>
    ///     The measured width of the value "2750 mm" in a row with the space before it.
    /// </summary>
    private const double MinimumValueWidth = 69;

    private const double Spacing = 8;

    /// <inheritdoc />
    protected override Size MeasureOverride(Size availableSize)
    {
        var (value, badge) = (Children[0], Children[1]);
        value.Measure(availableSize);
        badge.Measure(availableSize);
        var badgeWidth = FindBadgeWidth(availableSize.Width, value.DesiredSize.Width, badge.DesiredSize.Width);
        var occupiedWidth = AddSpacing(badgeWidth);
        value.Measure(availableSize.WithWidth(availableSize.Width - occupiedWidth));
        badge.Measure(availableSize.WithWidth(badgeWidth));

        return new Size(value.DesiredSize.Width + occupiedWidth, Math.Max(value.DesiredSize.Height, badge.DesiredSize.Height));
    }

    /// <inheritdoc />
    protected override Size ArrangeOverride(Size finalSize)
    {
        var (value, badge) = (Children[0], Children[1]);
        var badgeWidth = badge.DesiredSize.Width;
        var availableWidth = finalSize.Width - AddSpacing(badgeWidth);
        var valueWidth = badgeWidth > 0 ? Math.Min(value.DesiredSize.Width, availableWidth) : availableWidth;
        value.Arrange(new Rect(x: 0, y: 0, valueWidth, finalSize.Height));
        badge.Arrange(new Rect(valueWidth + Spacing, y: 0, badgeWidth, finalSize.Height));

        return finalSize;
    }

    private static double AddSpacing(double badgeWidth)
    {
        return badgeWidth > 0 ? badgeWidth + Spacing : 0;
    }

    private static double FindBadgeWidth(double width, double valueWidth, double badgeWidth)
    {
        var minimumWidth = Math.Min(badgeWidth, MinimumBadgeWidth);
        var availableWidth = width - Spacing - valueWidth;

        if (availableWidth >= minimumWidth)
        {
            return Math.Min(badgeWidth, availableWidth);
        }

        return width - Spacing - minimumWidth >= MinimumValueWidth ? minimumWidth : 0;
    }
}
