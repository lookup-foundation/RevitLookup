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
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace RevitLookup.Desktop.Inspector.Details;

/// <summary>
///     Represents the view of names and texts below each other.
/// </summary>
internal sealed partial class FactsView : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="FactsView" /> class.
    /// </summary>
    public FactsView()
    {
        InitializeComponent();
        AddHandler(SelectableTextBlock.CopyingToClipboardEvent, OnTextCopyingToClipboard);
    }

    /// <summary>
    ///     Gets or sets the names and the texts.
    /// </summary>
    [GeneratedStyledProperty]
    public partial IReadOnlyList<Fact>? Facts { get; set; }

    private void OnTextCopyingToClipboard(object? sender, RoutedEventArgs eventArgs)
    {
        if (eventArgs.Source is SelectableTextBlock { SelectedText: { Length: > 0 } text } textBlock && TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard)
        {
            // If the whole text is selected, the copy also contains the digits that the rounding hides
            var completeText = text == textBlock.Text ? (textBlock.DataContext as Fact)?.CompleteText : null;
            eventArgs.Handled = true;
            _ = clipboard.SetTextAsync(completeText ?? DetailsConverters.RemoveLineBreaks(text));
        }
    }
}
