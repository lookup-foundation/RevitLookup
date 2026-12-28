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
using Avalonia.Input;
using Avalonia.Input.Platform;
using Avalonia.Interactivity;

namespace RevitLookup.Desktop.Explorer;

/// <summary>
///     Represents the search of the tree.
/// </summary>
internal sealed partial class ExplorerSearchBox : TextBox
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="ExplorerSearchBox" /> class.
    /// </summary>
    public ExplorerSearchBox()
    {
        InitializeComponent();
        PastingFromClipboard += OnPastingFromClipboard;
    }

    /// <summary>
    ///     Gets or sets the tree that receives the focus after the search.
    /// </summary>
    [GeneratedStyledProperty]
    public partial ExplorerView? Tree { get; set; }

    /// <inheritdoc />
    protected override Type StyleKeyOverride => typeof(TextBox);

    private ExplorerViewModel ViewModel => (ExplorerViewModel)DataContext!;

    /// <inheritdoc />
    protected override void OnKeyDown(KeyEventArgs eventArgs)
    {
        switch (eventArgs.Key)
        {
            case Key.Enter when eventArgs.KeyModifiers is KeyModifiers.None:
                ViewModel.OpenMatchCommand.Execute(null);
                break;
            case Key.Escape:
                ViewModel.IsSearchOpen = false;
                Tree?.FocusRow();
                break;
            case Key.Down:
                Tree?.FocusRow();
                break;
            default:
                base.OnKeyDown(eventArgs);
                return;
        }

        eventArgs.Handled = true;
    }

    /// <inheritdoc />
    /// <remarks>An empty search closes. The menu of the text box also takes the focus, and it pastes into the open search.</remarks>
    protected override void OnLostFocus(FocusChangedEventArgs eventArgs)
    {
        base.OnLostFocus(eventArgs);

        if (string.IsNullOrEmpty(Text) && ContextFlyout is not { IsOpen: true })
        {
            ViewModel.IsSearchOpen = false;
        }
    }

    // A text box with one line ignores the text after the first line break, and a column of a spreadsheet has one value in each line
    private async void OnPastingFromClipboard(object? sender, RoutedEventArgs eventArgs)
    {
        eventArgs.Handled = true;

        if (TopLevel.GetTopLevel(this)?.Clipboard is { } clipboard && await clipboard.TryGetTextAsync() is { } text)
        {
            SelectedText = string.Join(", ", text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));
        }
    }
}
