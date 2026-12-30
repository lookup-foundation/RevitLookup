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
using Avalonia.Platform.Storage;

namespace RevitLookup.Desktop.Settings.Mcp;

/// <summary>
///     Represents the view of the page that adds the MCP server to the AI clients and selects its tools.
/// </summary>
/// <remarks>The view reads the settings of the clients and the server when it opens and when the window becomes active.</remarks>
internal sealed partial class McpPage : UserControl
{
    private Window? _window;

    /// <summary>
    ///     Initializes a new instance of the <see cref="McpPage" /> class.
    /// </summary>
    public McpPage()
    {
        InitializeComponent();
    }

    private McpPageViewModel ViewModel => (McpPageViewModel)DataContext!;

    /// <inheritdoc />
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs eventArgs)
    {
        base.OnAttachedToVisualTree(eventArgs);

        ViewModel.Open();
        _window = TopLevel.GetTopLevel(this) as Window;
        _window?.Activated += OnWindowActivated;
    }

    /// <inheritdoc />
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs eventArgs)
    {
        _window?.Activated -= OnWindowActivated;
        _window = null;

        base.OnDetachedFromVisualTree(eventArgs);
    }

    private void OnWindowActivated(object? sender, EventArgs eventArgs)
    {
        ViewModel.Refresh();
    }

    private void OnAutoConfigureClick(object? sender, RoutedEventArgs eventArgs)
    {
        // The focus of a hidden button moves to the start of the window
        var button = (Button)sender!;
        _window!.FocusManager.FindNextElement(NavigationDirection.Next)?.Focus(button.Classes.Contains(":focus-visible") ? NavigationMethod.Tab : NavigationMethod.Pointer);
    }

    private async void OnCopyConfigurationClick(object? sender, RoutedEventArgs eventArgs)
    {
        await _window!.Clipboard!.SetTextAsync(ViewModel.Configuration);
        ViewModel.Confirmation.ShowCommand.Execute(null);
    }

    private async void OnCopyClientConfigurationClick(object? sender, RoutedEventArgs eventArgs)
    {
        await _window!.Clipboard!.SetTextAsync(GetClient(sender).Configuration);
    }

    private async void OnOpenSettingsFileClick(object? sender, RoutedEventArgs eventArgs)
    {
        var file = new FileInfo(GetClient(sender).SettingsPath);
        if (file.Exists && await _window!.Launcher.LaunchFileInfoAsync(file))
        {
            return;
        }

        // The nearest folder opens if the file is missing or has no associated program
        var folder = file.Directory!;
        while (!folder.Exists)
        {
            folder = folder.Parent!;
        }

        await _window!.Launcher.LaunchDirectoryInfoAsync(folder);
    }

    private static AiClientViewModel GetClient(object? menuItem)
    {
        return (AiClientViewModel)((StyledElement)menuItem!).DataContext!;
    }
}
