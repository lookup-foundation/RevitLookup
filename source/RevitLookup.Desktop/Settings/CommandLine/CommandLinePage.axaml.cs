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
using RevitLookup.Desktop.Menus;

namespace RevitLookup.Desktop.Settings.CommandLine;

/// <summary>
///     Represents the view of the page that explains the command line.
/// </summary>
/// <remarks>The view searches for the program each time it opens.</remarks>
internal sealed partial class CommandLinePage : UserControl
{
    /// <summary>
    ///     Initializes a new instance of the <see cref="CommandLinePage" /> class.
    /// </summary>
    public CommandLinePage()
    {
        InitializeComponent();
    }

    private CommandLinePageViewModel ViewModel => (CommandLinePageViewModel)DataContext!;

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs eventArgs)
    {
        base.OnAttachedToVisualTree(eventArgs);

        ViewModel.Refresh();
    }

    // The application logs an exception of the clipboard
    private async void OnCopyClick(object? sender, RoutedEventArgs eventArgs)
    {
        var command = (CommandExample)((Control)sender!).DataContext!;
        await this.CopyAsync(ViewModel.CreateCopyText(command));
        command.Confirmation.ShowCommand.Execute(null);
    }
}
