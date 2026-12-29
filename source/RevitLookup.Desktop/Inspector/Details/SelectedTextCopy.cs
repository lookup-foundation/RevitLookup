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
using Avalonia.Interactivity;
using RevitLookup.Desktop.Menus;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Copies the texts that a person selects in a pane.
/// </summary>
internal static class SelectedTextCopy
{
    /// <summary>
    ///     Removes the invisible characters of <see cref="DetailsConverters.BreakableText" /> from each text that a person copies in a pane.
    /// </summary>
    /// <param name="pane">The pane.</param>
    /// <remarks>If a person selects the whole text of a <see cref="Fact" />, the copy also contains the digits that the rounding hides.</remarks>
    public static void Attach(Control pane)
    {
        pane.AddHandler(SelectableTextBlock.CopyingToClipboardEvent, OnTextCopyingToClipboard);
    }

    private static void OnTextCopyingToClipboard(object? sender, RoutedEventArgs eventArgs)
    {
        if (eventArgs.Source is SelectableTextBlock { SelectedText: { Length: > 0 } text } textBlock)
        {
            var completeText = text == textBlock.Text ? (textBlock.DataContext as Fact)?.CompleteText : null;
            eventArgs.Handled = true;
            _ = textBlock.CopyAsync(completeText ?? DetailsConverters.RemoveLineBreaks(text));
        }
    }
}
