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
using Avalonia.Interactivity;

namespace RevitLookup.Desktop.Appearance;

/// <summary>
///     Contains the attached property that shows the complete text of a trimmed <see cref="TextBlock" /> in a tip.
/// </summary>
internal static partial class TrimmedText
{
    static TrimmedText()
    {
        HasToolTipProperty.Changed.AddClassHandler<TextBlock>(OnHasToolTipChanged);
    }

    /// <summary>
    ///     Gets a value indicating whether the specified <see cref="TextBlock" /> has a tip while its text is trimmed.
    /// </summary>
    /// <param name="textBlock">The text.</param>
    /// <returns><see langword="true" /> if the trimmed text has a tip; otherwise, <see langword="false" />.</returns>
    [GeneratedAttachedProperty]
    public static partial bool GetHasToolTip(TextBlock textBlock);

    private static void OnHasToolTipChanged(TextBlock textBlock, AvaloniaPropertyChangedEventArgs change)
    {
        textBlock.RemoveHandler(ToolTip.ToolTipOpeningEvent, OnToolTipOpening);
        if (!change.GetNewValue<bool>())
        {
            textBlock.ClearValue(ToolTip.TipProperty);
            return;
        }

        textBlock[!ToolTip.TipProperty] = textBlock[!TextBlock.TextProperty];
        textBlock.AddHandler(ToolTip.ToolTipOpeningEvent, OnToolTipOpening);
    }

    private static void OnToolTipOpening(object? sender, CancelRoutedEventArgs eventArgs)
    {
        eventArgs.Cancel = !((TextBlock)sender!).TextLayout.TextLines.Any(static line => line.HasCollapsed);
    }
}
